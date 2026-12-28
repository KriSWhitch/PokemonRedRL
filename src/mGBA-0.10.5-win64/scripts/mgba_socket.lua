-- Resolve the lua/ library directory relative to this script's own location instead of a hardcoded absolute path
local function scriptDir()
    local source = debug.getinfo(1, "S").source
    if source:sub(1, 1) == "@" then source = source:sub(2) end
    return source:match("^(.*)[/\\][^/\\]+$") or "."
end

local SCRIPT_DIR = scriptDir()
package.path = package.path .. ";" .. SCRIPT_DIR .. "\\..\\lua\\?.lua"
package.cpath = package.cpath .. ";" .. SCRIPT_DIR .. "\\..\\lua\\?.dll"

local socket = require("socket")
local json = require("lunajson")

-- Configuration
local HOST = "127.0.0.1"
local PORT = 12345
if arg and arg[1] then
    PORT = tonumber(arg[1]) or PORT -- Если аргумент некорректный, используется значение по умолчанию
end
local TIMEOUT = 0
local OPERATION_TIMEOUT = 5
local MAX_COMMAND_BYTES = 1024
local MAX_RESPONSE_BYTES = 65536
local PROGRESS_EVIDENCE_SCHEMA = "mgba.progress-evidence.v1"
local MAX_PROGRESS_EVIDENCE_BYTES = 2048
local PROGRESS_EVIDENCE_REASONS = {
    capture_busy = true,
    core_not_ready = true,
    generation_exhausted = true,
    hash_failure = true,
    image_unavailable = true,
    lifecycle_unverified = true,
    mutation_in_progress = true,
    owner_thread_unavailable = true,
    sequence_exhausted = true,
    unsupported_build = true,
    unsupported_read_map = true,
    unsupported_rom = true
}

-- Memory addresses

-- Base game data
local PLAYER_HP_ADDR = 0xD16B
local PLAYER_X_ADDR = 0xD362
local PLAYER_Y_ADDR = 0xD361
local PLAYER_MAP_ADDR = 0xD35E           -- Current map ID
local PLAYER_MONEY_ADDR = 0xD347         -- Money (3 bytes in BCD format)
local PLAYER_BADGES_ADDR = 0xD356        -- Badges (bitmask: 0b76543210)
local PLAYER_DIRECTION_ADDR = 0xD367     -- Facing direction (0x00-0x03)

-- Pokemon party data
local PARTY_COUNT_ADDR = 0xD163          -- Number of Pokemon in party (1-6)

-- Party Pokemon data (each 44 bytes)
local PARTY_POKEMON_1_ADDR = 0xD164  -- First Pokemon
local PARTY_POKEMON_2_ADDR = 0xD190  -- Second Pokemon
local PARTY_POKEMON_3_ADDR = 0xD1BC   -- Third Pokemon
local PARTY_POKEMON_4_ADDR = 0xD1E8   -- Fourth Pokemon
local PARTY_POKEMON_5_ADDR = 0xD214   -- Fifth Pokemon
local PARTY_POKEMON_6_ADDR = 0xD240   -- Sixth Pokemon

-- Pokemon data structure offsets
local POKEMON_STRUCT = {
    SPECIES       = 0x00,  -- Species ID (1 byte)
    CURRENT_HP    = 0x01,  -- Current HP (2 bytes, little-endian)
    LEVEL         = 0x03,  -- Level (1 byte)
    STATUS        = 0x04,  -- Status condition (0x00 = normal)
    TYPE_1        = 0x05,  -- Type 1 (1 byte)
    TYPE_2        = 0x06,  -- Type 2 (1 byte)
    MOVE_1        = 0x08,  -- Move 1 ID
    MOVE_2        = 0x09,  -- Move 2 ID
    MOVE_3        = 0x0A,
    MOVE_4        = 0x0B,
    MAX_HP        = 0x22,  -- Max HP (2 bytes)
    ATTACK        = 0x23,  -- Attack stat (2 bytes)
    DEFENSE       = 0x25,  -- Defense stat (2 bytes)
    SPEED         = 0x27,  -- Speed stat (2 bytes)
    SPECIAL       = 0x29,  -- Special stat (2 bytes)
}

-- Inventory data
local BAG_ITEMS_ADDR = 0xD31D   -- Bag items ([ID][quantity] pairs, terminated with 0xFF)
local PC_ITEMS_ADDR = 0xD53D    -- PC items (same format as bag)

-- Battle data
local ENEMY_SPECIES_ADDR = 0xCFE5   -- Current enemy Pokemon species
local ENEMY_HP_ADDR = 0xCFE6        -- Enemy current HP (2 bytes)
local ENEMY_STATUS_ADDR = 0xCFE8    -- Enemy status condition

local ENEMY_COUNT = 0xD89C
local IN_BATTLE_FLAG = 0xD057
local BATTLE_WON_FLAG = 0xCD3A
local FIRST_ENEMY_TRAINER_ID_ADDR = 0xD8B0  -- Added for trainer battle detection

-- Miscellaneous
local DAYCARE_POKEMON_ADDR = 0xD30C  -- Daycare Pokemon data
local CURRENT_BOX_ADDR = 0xDA80      -- Current storage box (1-12)
local TRAINER_ID_ADDR = 0xD35A       -- Trainer ID (2 bytes)

-- Преобразуем таблицу BUTTONS в более удобный формат для битовых операций
local BUTTON_VALUES = {
    ButtonA = 0,
    ButtonB = 1,
    ButtonSelect = 2,
    ButtonStart = 3,
    ButtonRight = 4,
    ButtonLeft = 5,
    ButtonUp = 6,
    ButtonDown = 7
}

-- Server initialization
local server = assert(socket.bind(HOST, PORT))
server:settimeout(TIMEOUT)
console:log("Server started at "..HOST..":"..PORT)

local client = nil
local receive_buffer = ""
local pending_response = nil
local send_offset = 1
local operation_started = nil
local operation_last_time = nil
local close_after_send = false
local previous_input = 0
local current_input = 0

-- Конфигурация управления
local BUTTON_PRESS_DURATION = 15  -- Длительность нажатия кнопки в кадрах (примерно 250мс при 60fps)
local keyEventQueue = {}          -- Очередь событий нажатия кнопок

-- Функция для создания битовой маски из списка кнопок
local function createButtonMask(buttons)
    local mask = 0
    for _, button in ipairs(buttons) do
        if BUTTON_VALUES[button] then
            mask = mask | (1 << BUTTON_VALUES[button])
        end
    end
    return mask
end

-- Добавляем событие нажатия кнопки в очередь
local function enqueueButtonPress(button, duration)
    local mask = createButtonMask({button})
    local startFrame = emu:currentFrame()
    local endFrame = startFrame + (duration or BUTTON_PRESS_DURATION)
    
    table.insert(keyEventQueue, {
        mask = mask,
        startFrame = startFrame,
        endFrame = endFrame,
        pressed = false
    })
    
    console:log(string.format("Button enqueued: %s (mask: 0x%X, frames: %d-%d)", 
        button, mask, startFrame, endFrame))
end

-- Основная функция обработки ввода, вызывается каждый кадр
local function updateInput()
    local currentFrame = emu:currentFrame()
    local indexesToRemove = {}

    -- Обрабатываем все события в очереди
    for index, event in ipairs(keyEventQueue) do
        if currentFrame >= event.startFrame and currentFrame <= event.endFrame then
            if not event.pressed then
                -- Нажимаем кнопку в первый кадр события
                emu:addKeys(event.mask)
                event.pressed = true
                console:log(string.format("Button pressed: 0x%X at frame %d", event.mask, currentFrame))
            end
        elseif currentFrame > event.endFrame then
            -- Отпускаем кнопку после завершения события
            emu:clearKeys(event.mask)
            table.insert(indexesToRemove, index)
            console:log(string.format("Button released: 0x%X at frame %d", event.mask, currentFrame))
        end
    end

    -- Удаляем завершенные события из очереди
    for i = #indexesToRemove, 1, -1 do
        table.remove(keyEventQueue, indexesToRemove[i])
    end
end

-- Reads Pokemon data from memory
local function read_pokemon_data(base_addr)
    local data = {}
    
    data.species = emu:read8(base_addr + POKEMON_STRUCT.SPECIES) or 0
    data.level = emu:read8(base_addr + POKEMON_STRUCT.LEVEL) or 0
    data.status = emu:read8(base_addr + POKEMON_STRUCT.STATUS) or 0
    
    -- Read 2-byte values as little-endian
    data.current_hp = emu:read16(base_addr + POKEMON_STRUCT.CURRENT_HP) or 0
    data.max_hp = emu:read16(base_addr + POKEMON_STRUCT.MAX_HP) or 0
    
    data.moves = {
        emu:read8(base_addr + POKEMON_STRUCT.MOVE_1),
        emu:read8(base_addr + POKEMON_STRUCT.MOVE_2),
        emu:read8(base_addr + POKEMON_STRUCT.MOVE_3),
        emu:read8(base_addr + POKEMON_STRUCT.MOVE_4)
    }
    
    data.attack = emu:read16(base_addr + POKEMON_STRUCT.ATTACK) or 0
    data.defense = emu:read16(base_addr + POKEMON_STRUCT.DEFENSE) or 0
    data.speed = emu:read16(base_addr + POKEMON_STRUCT.SPEED) or 0
    data.special = emu:read16(base_addr + POKEMON_STRUCT.SPECIAL) or 0
    
    return data
end

local function in_trainer_battle()
    -- Check if we're in any battle first
    if emu:read8(IN_BATTLE_FLAG) == 0 then
        return false
    end
    
    -- Check if this is a trainer battle by looking at the enemy data structure
    -- Trainer battles have trainer IDs for each Pokémon
    local first_pokemon_trainer_id = emu:read16(FIRST_ENEMY_TRAINER_ID_ADDR)  -- Trainer ID of first enemy Pokémon
    
    -- Wild Pokémon will have 0 for trainer ID, trainer battles will have actual IDs
    return first_pokemon_trainer_id ~= 0
end

-- Gets player's current map position
local function get_player_location()
    local x = emu:read8(PLAYER_X_ADDR)
    local y = emu:read8(PLAYER_Y_ADDR)
    local map = emu:read8(PLAYER_MAP_ADDR)
    return map, x, y
end

-- Converts 3-byte BCD value to integer
local function read3ByteBCD(address)
    local byte1 = emu:read8(address)    -- Most significant byte
    local byte2 = emu:read8(address + 1)-- Middle byte
    local byte3 = emu:read8(address + 2)-- Least significant byte
    
    -- Converts single byte BCD to number
    local function bcdToNum(b)
        return math.floor(b / 16) * 10 + (b % 16)
    end
    
    return bcdToNum(byte1) * 10000 + 
           bcdToNum(byte2) * 100 + 
           bcdToNum(byte3)
end

local function close_client()
    if client then client:close() end
    client = nil
    receive_buffer = ""
    pending_response = nil
    send_offset = 1
    operation_started = nil
    operation_last_time = nil
    close_after_send = false
end

local function operation_expired()
    if not operation_started then return false end
    local now = socket.gettime()
    local moved_backwards = operation_last_time and now < operation_last_time
    operation_last_time = now
    return moved_backwards or now < operation_started or now - operation_started >= OPERATION_TIMEOUT
end

local function remaining_budget_ms()
    if not operation_started then return nil end
    local now = socket.gettime()
    local moved_backwards = operation_last_time and now < operation_last_time
    operation_last_time = now
    if moved_backwards or now < operation_started then return nil end
    local remaining = OPERATION_TIMEOUT - (now - operation_started)
    if remaining <= 0 then return nil end
    return math.floor(remaining * 1000)
end

local function receive_command()
    local remaining = MAX_COMMAND_BYTES - #receive_buffer
    local data, err, partial = client:receive(remaining)
    local chunk = data or partial or ""
    if #chunk > remaining or (err and err ~= "timeout") then
        close_client()
        return nil
    end
    if #chunk > 0 and not operation_started then operation_started = socket.gettime() end
    receive_buffer = receive_buffer .. chunk
    if operation_expired() then
        close_client()
        return nil
    end
    local newline = receive_buffer:find("\n", 1, true)
    if newline then
        if newline ~= #receive_buffer or receive_buffer:find("\r", 1, true)
            or not utf8.len(receive_buffer) then
            close_client()
            return nil
        end
        local command = receive_buffer:sub(1, -2)
        receive_buffer = ""
        return command
    end
    if #receive_buffer >= MAX_COMMAND_BYTES then close_client() end
    return nil
end

local function send_response()
    local sent, err, partial = client:send(pending_response, send_offset)
    local last = sent or partial
    if type(last) ~= "number" or last % 1 ~= 0 or last < send_offset - 1
        or last > #pending_response or (err and err ~= "timeout") or operation_expired() then
        close_client()
        return
    end
    send_offset = last + 1
    if send_offset > #pending_response then
        pending_response = nil
        operation_started = nil
        operation_last_time = nil
        send_offset = 1
        if close_after_send then close_client() end
    end
end

local function valid_response(response)
    return type(response) == "string" and #response <= MAX_RESPONSE_BYTES and response:sub(-1) == "\n"
        and response:find("\n", 1, true) == #response and not response:find("\r", 1, true)
        and utf8.len(response)
end

local function decode_request(command)
    local objects, depth = {}, 0
    local function enter()
        depth = depth + 1
        if depth > 8 then error("Request nesting limit exceeded") end
    end
    json.newparser(command, {
        startobject = function() enter(); table.insert(objects, {}) end,
        endobject = function() table.remove(objects); depth = depth - 1 end,
        startarray = enter,
        endarray = function() depth = depth - 1 end,
        key = function(key)
            local fields = objects[#objects]
            if fields[key] then error("Duplicate request property") end
            fields[key] = true
        end
    }).run()
    return json.decode(command, nil, {})
end

local function exact_fields(value, fields)
    if type(value) ~= "table" then return false end
    local remaining = {}
    for _, field in ipairs(fields) do remaining[field] = true end
    for key in pairs(value) do
        if not remaining[key] then return false end
        remaining[key] = nil
    end
    return next(remaining) == nil
end

local function is_uint(value, maximum)
    return type(value) == "number" and value >= 0 and value <= maximum and value == math.floor(value)
end

local function is_positive_integer(value)
    return type(value) == "number" and value > 0 and value < math.huge and value == math.floor(value)
end

local function is_lower_hex(value, length)
    return type(value) == "string" and #value == length and value:match("^[0-9a-f]+$") ~= nil
end

local function valid_evidence_payload(payload)
    local ok, value = pcall(decode_request, payload)
    if not ok or type(value) ~= "table" or value.schema ~= PROGRESS_EVIDENCE_SCHEMA then
        return false
    end
    if value.status == "unavailable" or value.status == "unsupported" then
        return exact_fields(value, {"schema", "status", "reason"})
            and type(value.reason) == "string" and PROGRESS_EVIDENCE_REASONS[value.reason] == true
    end
    if value.status ~= "valid" or not exact_fields(value, {
        "schema", "status", "producer_build_id", "source_id", "generation", "sequence",
        "rom_size", "rom_sha256", "read_map_id", "facts"
    }) then
        return false
    end
    local facts = value.facts
    return type(value.producer_build_id) == "string" and #value.producer_build_id > 0
        and #value.producer_build_id <= 128 and not value.producer_build_id:find("%c")
        and is_lower_hex(value.source_id, 32)
        and is_positive_integer(value.generation)
        and is_positive_integer(value.sequence)
        and is_uint(value.rom_size, 16777216) and value.rom_size > 0
        and is_lower_hex(value.rom_sha256, 64)
        and type(value.read_map_id) == "string" and #value.read_map_id > 0
        and #value.read_map_id <= 128 and not value.read_map_id:find("%c")
        and exact_fields(facts, {
            "badges_mask", "hof_team_count", "event_got_starter", "event_got_pokedex",
            "event_beat_champion_rival", "post_credits_return"
        })
        and is_uint(facts.badges_mask, 255) and is_uint(facts.hof_team_count, 255)
        and type(facts.event_got_starter) == "boolean"
        and type(facts.event_got_pokedex) == "boolean"
        and type(facts.event_beat_champion_rival) == "boolean"
        and type(facts.post_credits_return) == "boolean"
end

local function handle_evidence(request)
    if not exact_fields(request, {"version", "request_id", "kind", "payload"})
        or request.version ~= 1 or request.kind ~= "evidence"
        or type(request.request_id) ~= "string" or #request.request_id ~= 32
        or not request.request_id:match("^[0-9a-f]+$")
        or not exact_fields(request.payload, {"schema", "read_map_id"})
        or request.payload.schema ~= PROGRESS_EVIDENCE_SCHEMA
        or type(request.payload.read_map_id) ~= "string"
        or #request.payload.read_map_id == 0 or #request.payload.read_map_id > 128
        or request.payload.read_map_id:find("%c") then
        return nil
    end
    if operation_expired() then return nil end

    local native_payload
    if type(emu.progressEvidence) == "function" then
        local remaining = remaining_budget_ms()
        if not remaining then return nil end
        local ok, result = pcall(emu.progressEvidence, emu, request.payload.read_map_id, remaining)
        if not ok then
            console:log("Progress evidence capture failed: " .. tostring(result))
            return nil
        end
        native_payload = result
    else
        native_payload = '{"schema":"' .. PROGRESS_EVIDENCE_SCHEMA ..
            '","status":"unsupported","reason":"unsupported_build"}'
    end
    if type(native_payload) ~= "string" or #native_payload > MAX_PROGRESS_EVIDENCE_BYTES
        or native_payload:sub(1, 1) ~= "{" or native_payload:sub(-1) ~= "}"
        or native_payload:find("[\r\n]") or not valid_evidence_payload(native_payload) then
        return nil
    end

    local response = '{"version":1,"request_id":"' .. request.request_id ..
        '","kind":"evidence","payload":' .. native_payload .. '}\n'
    if not valid_response(response) or operation_expired() then return nil end
    return response
end

local function handle_action(command, parsed_request, parse_succeeded)
    local ok, request = parse_succeeded, parsed_request
    if ok == nil then ok, request = pcall(decode_request, command) end
    if not ok or type(request) ~= "table" or type(request.request_id) ~= "string"
        or #request.request_id ~= 32 or not request.request_id:match("^[0-9a-f]+$")
        or type(request.kind) ~= "string" or #request.kind == 0 or #request.kind > 32 then
        return nil
    end
    local failure
    if not exact_fields(request, {"version", "request_id", "kind", "payload"}) or type(request.version) ~= "number" then
        failure = "invalid_request"
    elseif request.version ~= 1 then
        failure = "unsupported_version"
    elseif request.kind ~= "action" then
        failure = "unsupported_kind"
    elseif not exact_fields(request.payload, {"button"}) or type(request.payload.button) ~= "string" then
        failure = "invalid_request"
    elseif BUTTON_VALUES[request.payload.button] == nil then
        failure = "unsupported_button"
    end
    local payload = failure and {outcome = "rejected", error = failure} or {outcome = "accepted"}
    local encoded_ok, encoded = pcall(json.encode, {
        version = 1, request_id = request.request_id, kind = request.kind, payload = payload
    })
    if not encoded_ok or type(encoded) ~= "string" then return nil end
    local response = encoded .. "\n"
    if not valid_response(response) or operation_expired() then return nil end
    if not failure then
        local enqueued = pcall(enqueueButtonPress, request.payload.button)
        if not enqueued then return nil end
    end
    return response
end

-- Main emulation loop (called every frame)
local function frame_callback()
    -- Обновляем состояние ввода
    updateInput()
    
    -- Accept new client connections
    if not client then
        client = server:accept()
        if client then
            client:settimeout(TIMEOUT)
            console:log("Client connected")
        end
    end
    
    -- Process client commands
    if client then
        if operation_expired() then
            close_client()
            return
        end
        if pending_response then
            send_response()
            return
        end
        local cmd = receive_command()
        if cmd then
            console:log("Received command:"..cmd)
            
            local response
            if cmd:match("^%s*{") then
                local parsed, request = pcall(decode_request, cmd)
                if parsed and type(request) == "table" and request.kind == "evidence" then
                    response = handle_evidence(request)
                else
                    response = handle_action(cmd, request, parsed)
                end
                if not response then
                    close_client()
                    return
                end
            elseif cmd == "get_state" then
                local state = {}
    
                -- Base player data
                state.hp = emu:read8(PLAYER_HP_ADDR)
                state.map, state.x, state.y = get_player_location()
                
                -- New data
                state.direction = emu:read8(PLAYER_DIRECTION_ADDR)
                state.badges = emu:read8(PLAYER_BADGES_ADDR)
                state.money = read3ByteBCD(PLAYER_MONEY_ADDR)
                
                -- Battle detection
                state.in_battle = emu:read8(IN_BATTLE_FLAG) ~= 0  -- Battle flag
                state.battle_won = emu:read8(BATTLE_WON_FLAG) ~= 0 -- Battle result flag
                state.in_trainer_battle = in_trainer_battle()
                
                -- Party Pokemon data
                local party_count = emu:read8(PARTY_COUNT_ADDR)
                state.party = {}
                
                local addresses = {
                    PARTY_POKEMON_1_ADDR, PARTY_POKEMON_2_ADDR,
                    PARTY_POKEMON_3_ADDR, PARTY_POKEMON_4_ADDR,
                    PARTY_POKEMON_5_ADDR, PARTY_POKEMON_6_ADDR
                }
                
                for i = 1, 6 do
                    local pokemon = {exists = i <= party_count}
                    
                    if pokemon.exists then
                        pokemon = read_pokemon_data(addresses[i])
                        pokemon.exists = true  -- Update existence flag
                    end
                    
                    state.party[i] = pokemon
                end
                
                -- JSON serialization
                local ok, json_str = pcall(json.encode, state, {nulval=""})

                if not ok then
                    console:log("JSON error: "..json_str)
                    response = '{"error":"data_corruption"}\n'
                else
                    response = json_str.."\n"
                end
            elseif BUTTON_VALUES[cmd] then
                -- Вместо непосредственного нажатия кнопки добавляем событие в очередь
                enqueueButtonPress(cmd)
                response = "OK\n"
            elseif cmd == "ping" then
                response = "pong\n"
            elseif cmd == "disconnect" then
                response = "BYE\n"
                close_after_send = true
            else
                response = "UNKNOWN_COMMAND\n"
            end
            
            if not valid_response(response) or operation_expired() then
                close_client()
                return
            end
            pending_response = response
            send_response()
        end
    end
end

-- Register frame callback
callbacks:add('frame', frame_callback)

console:log("Script initialized - waiting for connections")