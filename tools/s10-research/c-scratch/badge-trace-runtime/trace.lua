package.path = package.path .. ";C:\\Users\\User\\.copilot\\repos\\copilot-worktrees\\PokemonRedRL\\kriswhitch-improved-invention\\additional_scripts\\badge-trace-runtime\\lua\\?.lua"
package.cpath = package.cpath .. ";C:\\Users\\User\\.copilot\\repos\\copilot-worktrees\\PokemonRedRL\\kriswhitch-improved-invention\\additional_scripts\\badge-trace-runtime\\lua\\?.dll"

local socket = require("socket")
local HOST = "127.0.0.1"
local PORT = 23459

local server = assert(socket.bind(HOST, PORT))
server:settimeout(0.01)
console:log("Read-only badge trace bridge listening on " .. HOST .. ":" .. PORT)

local client = nil

local function frame_callback()
    local frame = emu:currentFrame()

    if not client then
        client = server:accept()
        if client then
            client:settimeout(0.01)
            console:log("Badge trace client connected")
        end
    end

    if client then
        local line, err = client:receive("*l")
        if line then
            local pingId = string.match(line, "^ping,(%d+)$")
            local traceId = string.match(line, "^get_trace,(%d+)$")
            local response
            if pingId then
                response = "pong," .. pingId .. "\n"
            elseif traceId then
                local badges = emu:read8(0xD356)
                local d72a = emu:read8(0xD72A)
                local events = emu:read8(0xD755)
                local map = emu:read8(0xD35E)
                local y = emu:read8(0xD361)
                local x = emu:read8(0xD362)
                local direction = emu:read8(0xD367)
                response = string.format(
                    "%s,%d,%02X,%02X,%02X,%d,%d,%d,%d,%d\n",
                    traceId, frame, badges, d72a, events, (events & 0x80) ~= 0 and 1 or 0,
                    map, x, y, direction
                )
            elseif line == "disconnect" then
                client:send("BYE\n")
                client:close()
                client = nil
                return
            else
                response = "UNKNOWN_COMMAND\n"
            end
            client:send(response)
        elseif err == "closed" then
            client:close()
            client = nil
        end
    end
end

callbacks:add("frame", frame_callback)
