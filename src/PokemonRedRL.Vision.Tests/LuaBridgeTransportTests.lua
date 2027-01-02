local bridge_path = assert(arg[1], "Pass the production mgba_socket.lua path")
local selected_test = arg[2]
local passed, failed = 0, 0
local bridge_directory = assert(bridge_path:match("^(.*)[/\\][^/\\]+$"))
package.path = package.path .. ";" .. bridge_directory .. "/../lua/?.lua"
local json = require("lunajson")
local evidence_read_map_id = "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"
local valid_evidence_payload = '{"schema":"mgba.progress-evidence.v1","status":"valid",' ..
    '"producer_build_id":"mgba-s10-evidence-v1+c65e8a3d4666b0ea68a01578232452f31b185332",' ..
    '"source_id":"0123456789abcdef0123456789abcdef","generation":18446744073709551615,' ..
    '"sequence":9007199254740993,"rom_size":1048576,"rom_sha256":"' .. string.rep("a", 64) ..
    '","read_map_id":"' .. evidence_read_map_id .. '","facts":{"badges_mask":0,"hof_team_count":0,' ..
    '"event_got_starter":false,"event_got_pokedex":false,"event_beat_champion_rival":false,' ..
    '"post_credits_return":false}}'

local function equal(expected, actual)
    assert(expected == actual, string.format("expected %q, got %q", tostring(expected), tostring(actual)))
end

local function new_client()
    local peer = {incoming = "", outgoing = "", sends = {}, reads = 0, offsets = {}, closed = false}
    function peer:settimeout(timeout) self.timeout = timeout end
    function peer:close() self.closed = true end
    function peer:receive(pattern)
        assert(not self.closed, "read after close")
        self.reads = self.reads + 1
        if self.read_error then return nil, self.read_error, "" end
        if pattern == "*l" then
            local newline = self.incoming:find("\n", 1, true)
            if newline then
                local line = self.incoming:sub(1, newline - 1)
                self.incoming = self.incoming:sub(newline + 1)
                return line
            end
        else
            assert(type(pattern) == "number" and pattern > 0 and pattern <= 1024, "unbounded read")
            if #self.incoming >= pattern then
                local data = self.incoming:sub(1, pattern)
                self.incoming = self.incoming:sub(pattern + 1)
                return data
            end
        end
        local partial = self.incoming
        self.incoming = ""
        return nil, "timeout", partial
    end
    function peer:send(data, first)
        assert(not self.closed, "send after close")
        first = first or 1
        table.insert(self.offsets, first)
        local result = table.remove(self.sends, 1)
        local last = result and result.last or #data
        assert(last >= first - 1 and last <= #data, "invalid absolute send index")
        self.outgoing = self.outgoing .. data:sub(first, last)
        if result then return nil, result.error or "timeout", last end
        return last
    end
    return peer
end

local function new_context(peers)
    local context = {
        now = 0, frame = 0, enqueues = 0, key_calls = 0,
        evidence_calls = 0, evidence_payload = valid_evidence_payload
    }
    local server = {}
    function server:settimeout(timeout) context.server_timeout = timeout end
    function server:accept() return table.remove(peers, 1) end
    local environment = setmetatable({arg = {}, package = {path = "", cpath = ""}}, {__index = _G})
    environment.require = function(name)
        if name == "socket" then
            return {
                bind = function(host, port) equal("127.0.0.1", host); equal(12345, port); return server end,
                gettime = function() return context.now end
            }
        end
        if name == "lunajson" then
            return {
                decode = json.decode,
                newparser = json.newparser,
                encode = function(value, ...)
                    if context.encode_error then error("controlled encode failure") end
                    if context.encode_time then context.now = context.encode_time end
                    return context.json or json.encode(value, ...)
                end
            }
        end
        error("Unexpected module: " .. name)
    end
    environment.console = {log = function(_, message)
        if message:find("Button enqueued:", 1, true) then
            context.enqueues = context.enqueues + 1
            if context.enqueue_error then error("controlled failure after enqueue") end
        end
    end}
    environment.callbacks = {add = function(_, event, callback)
        equal("frame", event)
        context.callback = callback
    end}
    local emulator = {
        currentFrame = function() return context.frame end,
        read8 = function() return 0 end,
        read16 = function() return 0 end,
        addKeys = function() context.key_calls = context.key_calls + 1 end,
        clearKeys = function() context.key_calls = context.key_calls + 1 end
    }
    function emulator:progressEvidence(read_map_id, budget_ms)
        context.evidence_calls = context.evidence_calls + 1
        context.evidence_read_map_id = read_map_id
        context.evidence_budget_ms = budget_ms
        if context.evidence_time then context.now = context.evidence_time end
        if context.evidence_error then error("controlled evidence failure") end
        return context.evidence_payload
    end
    context.emulator = emulator
    environment.emu = emulator
    assert(loadfile(bridge_path, "t", environment))()
    function context:step(frames)
        frames = frames or 1
        assert(frames <= 600, "frame budget exceeded")
        for _ = 1, frames do
            self.frame = self.frame + 1
            self.callback()
        end
    end
    return context
end

if selected_test == "--stdio" then
    local instructions = 0
    debug.sethook(function()
        instructions = instructions + 10000
        assert(instructions <= 10000000, "instruction budget exceeded")
    end, "", 10000)
    local peer = new_client()
    local context = new_context({peer})
    io.stdout:write("READY\n")
    io.stdout:flush()
    local line = assert(io.stdin:read("*l"), "missing integration job")
    assert(#line <= 8192, "integration job exceeds bound")
    local job = json.decode(line)
    assert(type(job.wire) == "string" and #job.wire <= 1024, "invalid integration wire")
    assert(job.wire:match("^{") and job.wire:sub(-1) == "\n", "expected JSON frame")
    if type(job.native_payload) == "string" then context.evidence_payload = job.native_payload end
    peer.incoming = job.wire:sub(1, 17)
    context:step()
    equal(0, context.enqueues)
    equal("", peer.outgoing)
    peer.incoming = job.wire:sub(18)
    peer.sends = job.lost_ack and {{last = 0, error = "closed"}} or {{last = 1}, {last = 2}}
    context:step(23)
    io.stdout:write(json.encode({
        wire = peer.outgoing, closed = peer.closed, enqueues = context.enqueues, key_calls = context.key_calls,
        evidence_calls = context.evidence_calls, evidence_read_map_id = context.evidence_read_map_id,
        evidence_budget_ms = context.evidence_budget_ms
    }), "\n")
    io.stdout:flush()
    return
end

local function test(name, body)
    if selected_test and selected_test ~= name then return end
    local instructions = 0
    debug.sethook(function()
        instructions = instructions + 10000
        assert(instructions <= 10000000, "instruction budget exceeded")
    end, "", 10000)
    local ok, failure = xpcall(body, debug.traceback)
    debug.sethook()
    if ok then
        passed = passed + 1
        print("PASS " .. name)
    else
        failed = failed + 1
        io.stderr:write("FAIL " .. name .. "\n" .. failure .. "\n")
    end
end

test("fragmented_receive", function()
    local peer = new_client()
    local context = new_context({peer})
    peer.incoming = "pi"
    context:step()
    equal("", peer.outgoing)
    peer.incoming = "ng\n"
    context:step()
    equal("pong\n", peer.outgoing)
    equal(false, peer.closed)
end)

test("partial_send_offset", function()
    local peer = new_client()
    peer.incoming = "ping\n"
    peer.sends = {{last = 2}, {last = 3}}
    local context = new_context({peer})
    context:step()
    context:step()
    context:step()
    equal("pong\n", peer.outgoing)
    equal(0, #peer.sends)
    equal(1, peer.offsets[1])
    equal(3, peer.offsets[2])
    equal(4, peer.offsets[3])
    equal(1, peer.reads)
end)

test("nonblocking_every_frame", function()
    local peer = new_client()
    peer.incoming = "ping\n"
    local context = new_context({peer})
    context:step()
    equal(0, context.server_timeout)
    equal(0, peer.timeout)
    equal("pong\n", peer.outgoing)
end)

test("fragmented_utf8", function()
    local peer = new_client()
    local context = new_context({peer})
    peer.incoming = string.char(0xC3)
    context:step()
    equal(false, peer.closed)
    equal("", peer.outgoing)
    peer.incoming = string.char(0xA9) .. "\n"
    context:step()
    equal("UNKNOWN_COMMAND\n", peer.outgoing)
end)

local invalid_commands = {
    {"crlf", "ButtonA\r\n"},
    {"extra_line", "ButtonA\nping\n"},
    {"extra_suffix", "ButtonA\nx"},
    {"invalid_utf8", string.char(0xFF) .. "\n"},
    {"incomplete_utf8", string.char(0xC3) .. "\n"},
    {"surrogate_utf8", string.char(0xED, 0xA0, 0x80) .. "\n"},
    {"overlong_utf8", string.char(0xC0, 0xAF) .. "\n"},
    {"command_overflow", string.rep("a", 1024) .. "\n"},
    {"unterminated_at_limit", string.rep("a", 1024)}
}
for _, scenario in ipairs(invalid_commands) do
    test(scenario[1], function()
        local peer = new_client()
        peer.incoming = scenario[2]
        local context = new_context({peer})
        context:step()
        equal(true, peer.closed)
        equal("", peer.outgoing)
        equal(0, context.enqueues)
    end)
end

test("exact_command_limit", function()
    local peer = new_client()
    peer.incoming = string.rep(string.char(0xC3, 0xA9), 511) .. "a\n"
    local context = new_context({peer})
    context:step()
    equal(false, peer.closed)
    equal("UNKNOWN_COMMAND\n", peer.outgoing)
end)

local response_cases = {
    {"exact_response_limit", string.rep("a", 65535), false},
    {"response_overflow", string.rep("a", 65536), true},
    {"response_extra_line", "{}\npong", true},
    {"response_cr", "{}\r", true},
    {"response_invalid_utf8", string.char(0xFF), true}
}
for _, scenario in ipairs(response_cases) do
    test(scenario[1], function()
        local peer = new_client()
        peer.incoming = "get_state\n"
        local context = new_context({peer})
        context.json = scenario[2]
        context:step()
        equal(scenario[3], peer.closed)
        equal(scenario[3] and "" or scenario[2] .. "\n", peer.outgoing)
    end)
end

test("receive_eof", function()
    local first, second = new_client(), new_client()
    first.read_error = "closed"
    local context = new_context({first, second})
    context:step()
    equal(true, first.closed)
    second.incoming = "ping\n"
    context:step()
    equal("pong\n", second.outgoing)
end)

test("receive_deadline_does_not_renew", function()
    local peer = new_client()
    local context = new_context({peer})
    peer.incoming = "p"
    context:step()
    context.now = 4
    peer.incoming = "i"
    context:step()
    equal(false, peer.closed)
    context.now = 5
    peer.incoming = "ng\n"
    context:step()
    equal(true, peer.closed)
    equal("", peer.outgoing)
end)

test("deadline_includes_response", function()
    local peer = new_client()
    local context = new_context({peer})
    peer.incoming = "pi"
    context:step()
    context.now = 4
    peer.incoming = "ng\n"
    peer.sends = {{last = 2}}
    context:step()
    equal("po", peer.outgoing)
    context.now = 5
    context:step()
    equal(true, peer.closed)
    equal("po", peer.outgoing)
end)

test("pending_response_blocks_second_action", function()
    local peer = new_client()
    peer.incoming = "ButtonA\n"
    peer.sends = {{last = 0}, {last = 0}, {last = 0}}
    local context = new_context({peer})
    context:step()
    peer.incoming = "ButtonB\n"
    context:step(2)
    equal(1, peer.reads)
    equal(1, context.enqueues)
    equal("", peer.outgoing)
    equal(1, context.key_calls)
end)

test("lost_ack_does_not_reenqueue_or_stop_input", function()
    local peer = new_client()
    peer.incoming = "ButtonA\n"
    peer.sends = {{last = 1, error = "closed"}}
    local context = new_context({peer})
    context:step()
    equal(true, peer.closed)
    equal("O", peer.outgoing)
    context:step(20)
    equal(1, context.enqueues)
    equal(2, context.key_calls)
end)

test("disconnect_flushes_partial_bye", function()
    local peer = new_client()
    peer.incoming = "disconnect\n"
    peer.sends = {{last = 1}, {last = 2}}
    local context = new_context({peer})
    context:step(2)
    equal(false, peer.closed)
    equal("BY", peer.outgoing)
    context:step()
    equal("BYE\n", peer.outgoing)
    equal(true, peer.closed)
end)

test("new_client_drops_partial_state", function()
    local first, second = new_client(), new_client()
    first.incoming = "Button"
    local context = new_context({first, second})
    context:step()
    context.now = 5
    context:step()
    equal(true, first.closed)
    second.incoming = "ping\n"
    context:step()
    equal("pong\n", second.outgoing)
    equal(0, context.enqueues)
end)

test("backward_clock_invalidates_pending_exchange", function()
    local peer = new_client()
    peer.incoming = "ping\n"
    peer.sends = {{last = 0}, {last = 0}, {last = 0}}
    local context = new_context({peer})
    context:step()
    context.now = 4
    context:step()
    context.now = 3
    context:step()
    equal(true, peer.closed)
    equal("", peer.outgoing)
end)

test("fresh_budget_after_complete_response", function()
    local peer = new_client()
    peer.incoming = "ping\n"
    local context = new_context({peer})
    context:step()
    context.now = 10
    peer.incoming = "ping\n"
    context:step()
    equal(false, peer.closed)
    equal("pong\npong\n", peer.outgoing)
end)

test("v1_action_accepted_once", function()
    local peer = new_client()
    local request_id = string.rep("a", 32)
    peer.incoming = json.encode({version = 1, request_id = request_id, kind = "action", payload = {button = "ButtonA"}}) .. "\n"
    local context = new_context({peer})
    context:step()
    local response = json.decode(peer.outgoing)
    equal(1, response.version)
    equal(request_id, response.request_id)
    equal("action", response.kind)
    equal("accepted", response.payload.outcome)
    equal(1, context.enqueues)
    context:step(20)
    equal(1, context.enqueues)
    equal(2, context.key_calls)
end)

test("v1_malformed_json_never_enqueues", function()
    local peer = new_client()
    peer.incoming = "{\n"
    local context = new_context({peer})
    context:step()
    equal(0, context.enqueues)
    equal(true, peer.closed)
    equal("", peer.outgoing)
end)

local action_id = string.rep("b", 32)
local function action_request(button)
    return {version = 1, request_id = action_id, kind = "action", payload = {button = button or "ButtonA"}}
end

local evidence_id = string.rep("c", 32)
local function evidence_request()
    return {
        version = 1, request_id = evidence_id, kind = "evidence",
        payload = {schema = "mgba.progress-evidence.v1", read_map_id = evidence_read_map_id}
    }
end

test("v1_evidence_can_arrive_before_action_release_without_action_correlation", function()
    local peer = new_client()
    peer.incoming = json.encode(action_request()) .. "\n"
    local context = new_context({peer})
    context:step()
    local action_response = json.decode(peer.outgoing)
    equal(action_id, action_response.request_id)
    equal("accepted", action_response.payload.outcome)
    equal(0, context.key_calls)

    peer.outgoing = ""
    peer.incoming = json.encode(evidence_request()) .. "\n"
    context:step()
    local evidence_response = json.decode(peer.outgoing)
    equal(evidence_id, evidence_response.request_id)
    equal("valid", evidence_response.payload.status)
    equal(nil, evidence_response.payload.action_request_id)
    equal(1, context.evidence_calls)
    equal(1, context.key_calls)

    context:step(20)
    equal(2, context.key_calls)
end)

for _, button in ipairs({"ButtonA", "ButtonB", "ButtonSelect", "ButtonStart", "ButtonRight", "ButtonLeft", "ButtonUp", "ButtonDown"}) do
    test("v1_button_" .. button, function()
        local peer = new_client()
        peer.incoming = json.encode(action_request(button)) .. "\n"
        local context = new_context({peer})
        context:step()
        local response = json.decode(peer.outgoing)
        equal(action_id, response.request_id)
        equal("accepted", response.payload.outcome)
        equal(1, context.enqueues)
    end)
end

local rejected_requests = {
    {"version", function(request) request.version = 2 end, "unsupported_version"},
    {"version_type", function(request) request.version = "1" end, "invalid_request"},
    {"kind", function(request) request.kind = "progress" end, "unsupported_kind"},
    {"button", function(request) request.payload.button = "ButtonAB" end, "unsupported_button"},
    {"button_type", function(request) request.payload.button = false end, "invalid_request"},
    {"missing_button", function(request) request.payload = {} end, "invalid_request"},
    {"extra_payload", function(request) request.payload.extra = true end, "invalid_request"},
    {"extra_root", function(request) request.extra = true end, "invalid_request"}
}
for _, scenario in ipairs(rejected_requests) do
    test("v1_rejected_" .. scenario[1], function()
        local request = action_request()
        scenario[2](request)
        local peer = new_client()
        peer.incoming = json.encode(request) .. "\n"
        local context = new_context({peer})
        context:step()
        local response = json.decode(peer.outgoing)
        equal(action_id, response.request_id)
        equal(request.kind, response.kind)
        equal("rejected", response.payload.outcome)
        equal(scenario[3], response.payload.error)
        equal(0, context.enqueues)
    end)
end

local invalid_requests = {
    {"missing_id", '{"version":1,"kind":"action","payload":{"button":"ButtonA"}}'},
    {"invalid_id", '{"version":1,"request_id":"wrong","kind":"action","payload":{"button":"ButtonA"}}'},
    {"duplicate_id", '{"version":1,"request_id":"' .. action_id .. '","request_id":"' .. action_id .. '","kind":"action","payload":{"button":"ButtonA"}}'},
    {"duplicate_button", '{"version":1,"request_id":"' .. action_id .. '","kind":"action","payload":{"button":"ButtonA","button":"ButtonB"}}'},
    {"excessive_depth", '{"version":1,"request_id":"' .. action_id .. '","kind":"action","payload":{"button":"ButtonA","nested":' .. string.rep("[", 9) .. '0' .. string.rep("]", 9) .. '}}'},
    {"concatenated_json", json.encode(action_request()) .. '{}'}
}
for _, scenario in ipairs(invalid_requests) do
    test("v1_invalid_" .. scenario[1], function()
        local peer = new_client()
        peer.incoming = scenario[2] .. "\n"
        local context = new_context({peer})
        context:step()
        equal(true, peer.closed)
        equal("", peer.outgoing)
        equal(0, context.enqueues)
    end)
end

test("v1_null_extra_property_rejected", function()
    local peer = new_client()
    peer.incoming = '{"version":1,"request_id":"' .. action_id .. '","kind":"action","payload":{"button":"ButtonA","extra":null}}\n'
    local context = new_context({peer})
    context:step()
    local response = json.decode(peer.outgoing)
    equal("rejected", response.payload.outcome)
    equal("invalid_request", response.payload.error)
    equal(0, context.enqueues)
end)

for _, failure in ipairs({"encode_error", "enqueue_error", "encode_time"}) do
    test("v1_" .. failure, function()
        local peer = new_client()
        peer.incoming = json.encode(action_request()) .. "\n"
        local context = new_context({peer})
        context[failure] = failure == "encode_time" and 5 or true
        context:step()
        equal(true, peer.closed)
        equal("", peer.outgoing)
        equal(failure == "enqueue_error" and 1 or 0, context.enqueues)
        context:step(20)
        equal(failure == "enqueue_error" and 2 or 0, context.key_calls)
    end)
end

test("v1_fragmented_request_partial_ack_enqueues_once", function()
    local peer = new_client()
    local wire = json.encode(action_request()) .. "\n"
    peer.incoming = wire:sub(1, 45)
    local context = new_context({peer})
    context:step()
    equal(0, context.enqueues)
    peer.incoming = wire:sub(46)
    peer.sends = {{last = 10}, {last = 20}}
    context:step(3)
    local response = json.decode(peer.outgoing)
    equal("accepted", response.payload.outcome)
    equal(1, context.enqueues)
    equal(1, peer.offsets[1])
    equal(11, peer.offsets[2])
    equal(21, peer.offsets[3])
end)

test("v1_lost_ack_does_not_reenqueue", function()
    local peer = new_client()
    peer.incoming = json.encode(action_request()) .. "\n"
    peer.sends = {{last = 0, error = "closed"}}
    local context = new_context({peer})
    context:step(20)
    equal(true, peer.closed)
    equal("", peer.outgoing)
    equal(1, context.enqueues)
    equal(2, context.key_calls)
end)

test("v1_evidence_valid_correlates_and_preserves_uint64", function()
    local peer = new_client()
    peer.incoming = json.encode(evidence_request()) .. "\n"
    local context = new_context({peer})
    context:step()
    local response = json.decode(peer.outgoing)
    equal(1, response.version)
    equal(evidence_id, response.request_id)
    equal("evidence", response.kind)
    equal("valid", response.payload.status)
    equal(evidence_read_map_id, context.evidence_read_map_id)
    equal(5000, context.evidence_budget_ms)
    equal(1, context.evidence_calls)
    assert(peer.outgoing:find('"generation":18446744073709551615', 1, true))
    assert(peer.outgoing:find('"sequence":9007199254740993', 1, true))
end)

test("v1_evidence_uses_remaining_original_budget", function()
    local peer = new_client()
    local wire = json.encode(evidence_request()) .. "\n"
    peer.incoming = wire:sub(1, 17)
    local context = new_context({peer})
    context:step()
    context.now = 1.25
    peer.incoming = wire:sub(18)
    context:step()
    equal(3750, context.evidence_budget_ms)
    equal(1, context.evidence_calls)
    assert(peer.outgoing:find('"kind":"evidence"', 1, true))
end)

test("v1_evidence_preserves_explicit_unavailable_status", function()
    local peer = new_client()
    peer.incoming = json.encode(evidence_request()) .. "\n"
    local context = new_context({peer})
    context.evidence_payload =
        '{"schema":"mgba.progress-evidence.v1","status":"unavailable","reason":"core_not_ready"}'
    context:step()
    local response = json.decode(peer.outgoing)
    equal("unavailable", response.payload.status)
    equal("core_not_ready", response.payload.reason)
    equal(1, context.evidence_calls)
end)

test("v1_evidence_missing_native_api_is_explicitly_unsupported", function()
    local peer = new_client()
    peer.incoming = json.encode(evidence_request()) .. "\n"
    local context = new_context({peer})
    context.emulator.progressEvidence = nil
    context:step()
    local response = json.decode(peer.outgoing)
    equal("unsupported", response.payload.status)
    equal("unsupported_build", response.payload.reason)
    equal(0, context.evidence_calls)
end)

for _, scenario in ipairs({
    {"extra_root", function(request) request.extra = true end},
    {"wrong_schema", function(request) request.payload.schema = "other" end},
    {"invalid_id", function(request) request.request_id = "not-an-id" end},
    {"missing_map", function(request) request.payload.read_map_id = nil end}
}) do
    test("v1_evidence_rejects_" .. scenario[1], function()
        local request = evidence_request()
        scenario[2](request)
        local peer = new_client()
        peer.incoming = json.encode(request) .. "\n"
        local context = new_context({peer})
        context:step()
        equal(true, peer.closed)
        equal("", peer.outgoing)
        equal(0, context.evidence_calls)
    end)
end

test("v1_evidence_rejects_malformed_native_payload", function()
    local peer = new_client()
    peer.incoming = json.encode(evidence_request()) .. "\n"
    local context = new_context({peer})
    context.evidence_payload =
        '{"schema":"mgba.progress-evidence.v1","status":"valid","generation":1}'
    context:step()
    equal(true, peer.closed)
    equal("", peer.outgoing)
    equal(1, context.evidence_calls)
end)

test("v1_evidence_capture_error_closes_without_payload", function()
    local peer = new_client()
    peer.incoming = json.encode(evidence_request()) .. "\n"
    local context = new_context({peer})
    context.evidence_error = true
    context:step()
    equal(true, peer.closed)
    equal("", peer.outgoing)
    equal(1, context.evidence_calls)
end)

test("v1_evidence_late_capture_is_not_published", function()
    local peer = new_client()
    peer.incoming = json.encode(evidence_request()) .. "\n"
    local context = new_context({peer})
    context.evidence_time = 5
    context:step()
    equal(true, peer.closed)
    equal("", peer.outgoing)
    equal(1, context.evidence_calls)
end)

test("v1_evidence_partial_send_does_not_recapture", function()
    local peer = new_client()
    peer.incoming = json.encode(evidence_request()) .. "\n"
    peer.sends = {{last = 20}, {last = 40}}
    local context = new_context({peer})
    context:step(20)
    local response = json.decode(peer.outgoing)
    equal(evidence_id, response.request_id)
    equal("valid", response.payload.status)
    equal(1, context.evidence_calls)
    equal(3, #peer.offsets)
end)

assert(passed + failed > 0, "No test selected")
print(string.format("Lua bridge tests: %d passed, %d failed", passed, failed))
os.exit(failed == 0 and 0 or 1)