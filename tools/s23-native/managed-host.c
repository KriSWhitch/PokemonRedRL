/*
 * S23 windowless managed host for one emulator slot.
 *
 * The parent owns every input file and holds it read-locked while this process
 * runs. Control: "frame" / "stop" lines on stdin (EOF also stops). Status:
 * "S23 ..." lines on stdout. Frames: packed RGB24 over an inherited pipe.
 */
#include <winsock2.h>
#include <windows.h>
#include <shellapi.h>
#include <mgba/core/config.h>
#include <mgba/core/core.h>
#include <mgba/core/log.h>
#include <mgba/core/serialize.h>
#include <mgba/core/thread.h>
#include <mgba/gb/core.h>
#include <mgba/internal/gb/gb.h>
#include <mgba/internal/gb/serialize.h>
#include <mgba/script.h>
#include <mgba/script/console.h>
#include <mgba/script/context.h>
#include <mgba-util/vfs.h>
#include <fcntl.h>
#include <stddef.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <zlib.h>

#define GAME_WIDTH 160
#define GAME_HEIGHT 144
#define FRAME_BYTES (GAME_WIDTH * GAME_HEIGHT * 3)
#define MAX_STATE_FILE (4 * 1024 * 1024)
#define MAX_EXTDATA (4 * 1024 * 1024)

struct Host {
    HANDLE ready;
    HANDLE timer;
    CRITICAL_SECTION frameLock;
    mColor* pixels;
    unsigned stride;
    uint8_t latest[FRAME_BYTES];
    uint64_t sequence;
    LARGE_INTEGER nextFrame;
    LARGE_INTEGER frequency;

    const char* statePath;
    const char* scriptPath;
    int port;

    const char* failureStage;
    const char* failureReason;
};

static void fail(struct Host* host, const char* stage, const char* reason) {
    if (!host->failureReason) {
        host->failureStage = stage;
        host->failureReason = reason;
    }
}

static void log_to_stderr(struct mLogger* logger, int category, enum mLogLevel level,
                          const char* format, va_list args) {
    UNUSED(logger);
    if (!(level & (mLOG_FATAL | mLOG_ERROR | mLOG_WARN)) && category != _mLOG_CAT_SCRIPT) {
        return;
    }
    fprintf(stderr, "%s: ", mLogCategoryName(category));
    vfprintf(stderr, format, args);
    fputc('\n', stderr);
    fflush(stderr);
}

static struct mLogger stderrLogger = { .log = log_to_stderr };

static uint8_t* read_file(const char* path, size_t maximum, size_t* size) {
    struct VFile* vf = VFileOpen(path, O_RDONLY);
    if (!vf) return NULL;
    ssize_t length = vf->size(vf);
    uint8_t* data = NULL;
    if (length > 0 && (size_t) length <= maximum) {
        data = malloc((size_t) length);
        if (data && vf->read(vf, data, (size_t) length) != length) {
            free(data);
            data = NULL;
        }
    }
    vf->close(vf);
    if (data) *size = (size_t) length;
    return data;
}

static uint32_t be32(const uint8_t* p) {
    return ((uint32_t) p[0] << 24) | ((uint32_t) p[1] << 16) | ((uint32_t) p[2] << 8) | p[3];
}

static uint32_t le32(const uint8_t* p) {
    return ((uint32_t) p[3] << 24) | ((uint32_t) p[2] << 16) | ((uint32_t) p[1] << 8) | p[0];
}

static bool inflate_exact(uint8_t* out, size_t expected, const uint8_t* in, size_t length) {
    uLongf outLength = expected;
    uLong inLength = length;
    return uncompress2(out, &outLength, in, &inLength) == Z_OK &&
           outLength == expected && inLength == length;
}

/*
 * Upstream ignores gbAs decompression failures, so every chunk is checked here.
 * Returns NULL on success and provides the core state and optional savedata.
 */
static const char* validate_png_state(const uint8_t* data, size_t size, uint8_t* state,
                                      size_t stateSize, uint8_t** savedata, size_t* savedataSize) {
    static const uint8_t signature[] = { 0x89, 'P', 'N', 'G', 0x0D, 0x0A, 0x1A, 0x0A };
    if (size < sizeof(signature) || memcmp(data, signature, sizeof(signature))) {
        return "not_png_state";
    }
    unsigned states = 0;
    uint32_t seenTags[16];
    size_t tagCount = 0;
    size_t pos = sizeof(signature);
    while (size - pos >= 12) {
        uint32_t length = be32(data + pos);
        if (length > size - pos - 12) return "truncated_chunk";
        const uint8_t* type = data + pos + 4;
        const uint8_t* body = data + pos + 8;
        uLong crc = crc32(crc32(0, Z_NULL, 0), type, 4 + length);
        if ((uint32_t) crc != be32(body + length)) return "chunk_crc_mismatch";
        if (!memcmp(type, "gbAs", 4)) {
            if (++states != 1) return "duplicate_state_chunk";
            if (!inflate_exact(state, stateSize, body, length)) return "corrupt_state_chunk";
        } else if (!memcmp(type, "gbAx", 4)) {
            if (length < 8) return "short_extdata_chunk";
            uint32_t tag = le32(body);
            uint32_t itemSize = le32(body + 4);
            bool known = (tag > EXTDATA_NONE && tag <= EXTDATA_SCREENSHOT_DIMENSIONS) ||
                         tag == EXTDATA_META_TIME || tag == EXTDATA_META_CREATOR;
            if (!known || !itemSize || itemSize > MAX_EXTDATA) return "unsupported_extdata";
            for (size_t i = 0; i < tagCount; ++i) {
                if (seenTags[i] == tag) return "duplicate_extdata";
            }
            if (tagCount == 16) return "unsupported_extdata";
            seenTags[tagCount++] = tag;
            uint8_t* item = malloc(itemSize);
            if (!item || !inflate_exact(item, itemSize, body + 8, length - 8)) {
                free(item);
                return "corrupt_extdata";
            }
            if (tag == EXTDATA_SAVEDATA) {
                *savedata = item;
                *savedataSize = itemSize;
            } else {
                free(item);
            }
        } else if (!memcmp(type, "IEND", 4)) {
            if (pos + 12 + length != size) return "trailing_data";
            return states == 1 ? NULL : "missing_state_chunk";
        }
        pos += (size_t) length + 12;
    }
    return "missing_end_chunk";
}

#define SAME_FIELD(a, b, field) \
    (!memcmp(&(a)->field, &(b)->field, sizeof((a)->field)))

static void load_state(struct Host* host, struct mCore* core) {
    size_t size = 0;
    uint8_t* data = read_file(host->statePath, MAX_STATE_FILE, &size);
    size_t stateSize = core->stateSize(core);
    uint8_t* expected = malloc(stateSize);
    uint8_t* actual = malloc(stateSize);
    uint8_t* savedata = NULL;
    size_t savedataSize = 0;
    struct VFile* vf = NULL;
    const char* reason = NULL;

    if (!data || !expected || !actual || stateSize != sizeof(struct GBSerializedState)) {
        reason = "unreadable";
        goto done;
    }
    reason = validate_png_state(data, size, expected, stateSize, &savedata, &savedataSize);
    if (reason) goto done;
    const struct GBSerializedState* want = (const struct GBSerializedState*) expected;
    if (le32((const uint8_t*) &want->romCrc32) != ((struct GB*) core->board)->romCrc32) {
        reason = "rom_crc_mismatch";
        goto done;
    }
    vf = VFileFromConstMemory(data, size);
    if (!vf || !mCoreLoadStateNamed(core, vf, SAVESTATE_SAVEDATA | SAVESTATE_RTC)) {
        reason = "core_rejected";
        goto done;
    }
    core->saveState(core, actual);
    const struct GBSerializedState* got = (const struct GBSerializedState*) actual;
    if (!SAME_FIELD(want, got, cpu.pc) || !SAME_FIELD(want, got, cpu.sp) ||
        !SAME_FIELD(want, got, wram) || !SAME_FIELD(want, got, hram) ||
        !SAME_FIELD(want, got, vram) || !SAME_FIELD(want, got, oam)) {
        reason = "restore_mismatch";
        goto done;
    }
    if (savedata) {
        void* current = NULL;
        size_t currentSize = core->savedataClone(core, &current);
        size_t compared = currentSize < savedataSize ? currentSize : savedataSize;
        if (!current || compared < 0x2000 || memcmp(current, savedata, compared)) {
            reason = "savedata_mismatch";
        }
        free(current);
    }

done:
    if (reason) fail(host, "state", reason);
    if (vf) vf->close(vf);
    free(savedata);
    free(actual);
    free(expected);
    free(data);
}

static bool port_is_free(int port) {
    SOCKET probe = socket(AF_INET, SOCK_STREAM, IPPROTO_TCP);
    if (probe == INVALID_SOCKET) return false;
    BOOL exclusive = TRUE;
    struct sockaddr_in address = { 0 };
    address.sin_family = AF_INET;
    address.sin_addr.s_addr = htonl(INADDR_LOOPBACK);
    address.sin_port = htons((u_short) port);
    bool free_ = !setsockopt(probe, SOL_SOCKET, SO_EXCLUSIVEADDRUSE, (const char*) &exclusive,
                             sizeof(exclusive)) &&
                 !bind(probe, (const struct sockaddr*) &address, sizeof(address));
    closesocket(probe);
    return free_;
}

static void load_script(struct Host* host, struct mScriptContext* context) {
    char prelude[128];
    int length = snprintf(prelude, sizeof(prelude),
                          "package.path = ''\npackage.cpath = ''\n_G.arg = { [1] = '%d' }\n",
                          host->port);
    struct VFile* setup = VFileFromConstMemory(prelude, (size_t) length);
    struct VFile* script = VFileOpen(host->scriptPath, O_RDONLY);
    if (!port_is_free(host->port)) {
        fail(host, "script", "port_in_use");
    } else if (!setup || !mScriptContextLoadVF(context, "s23_prelude.lua", setup)) {
        fail(host, "script", "prelude_failed");
    } else if (!script || !mScriptContextLoadVF(context, host->scriptPath, script)) {
        fail(host, "script", "bridge_failed");
    }
    if (script) script->close(script);
    if (setup) setup->close(setup);
}

static void prepare_on_core_thread(struct mCoreThread* thread) {
    struct Host* host = thread->userData;
    if (host->statePath) load_state(host, thread->core);
    if (!host->failureReason) load_script(host, thread->scriptContext);
}

static void on_reset(struct mCoreThread* thread) {
    struct Host* host = thread->userData;
    mCoreThreadPauseFromThread(thread);
    SetEvent(host->ready);
}

static void pace(struct Host* host) {
    LARGE_INTEGER now;
    QueryPerformanceCounter(&now);
    LONGLONG period = (LONGLONG) (host->frequency.QuadPart / 59.7275);
    if (!host->nextFrame.QuadPart || now.QuadPart - host->nextFrame.QuadPart > period * 4) {
        host->nextFrame = now;
    }
    host->nextFrame.QuadPart += period;
    LONGLONG wait = host->nextFrame.QuadPart - now.QuadPart;
    if (wait <= 0) return;
    if (host->timer) {
        LARGE_INTEGER due;
        due.QuadPart = -(wait * 10000000 / host->frequency.QuadPart);
        if (SetWaitableTimer(host->timer, &due, 0, NULL, NULL, FALSE)) {
            WaitForSingleObject(host->timer, 100);
            return;
        }
    }
    Sleep((DWORD) (wait * 1000 / host->frequency.QuadPart));
}

static void on_frame(struct mCoreThread* thread) {
    struct Host* host = thread->userData;
    unsigned width, height;
    thread->core->currentVideoSize(thread->core, &width, &height);
    /* SGB titles may render a 256x224 border around the 160x144 game area. */
    if ((width == GAME_WIDTH && height == GAME_HEIGHT) || (width == 256 && height == 224)) {
        unsigned left = (width - GAME_WIDTH) / 2;
        unsigned top = (height - GAME_HEIGHT) / 2;
        EnterCriticalSection(&host->frameLock);
        for (unsigned y = 0; y < GAME_HEIGHT; ++y) {
            const mColor* row = host->pixels + (size_t) (y + top) * host->stride + left;
            uint8_t* out = host->latest + (size_t) y * GAME_WIDTH * 3;
            for (unsigned x = 0; x < GAME_WIDTH; ++x) {
                uint32_t color = row[x];
                out[x * 3] = color & 0xff;
                out[x * 3 + 1] = (color >> 8) & 0xff;
                out[x * 3 + 2] = (color >> 16) & 0xff;
            }
        }
        ++host->sequence;
        LeaveCriticalSection(&host->frameLock);
    }
    pace(host);
}

static bool write_all(HANDLE pipe, const void* data, DWORD size) {
    const uint8_t* bytes = data;
    while (size) {
        DWORD written = 0;
        if (!WriteFile(pipe, bytes, size, &written, NULL) || !written) return false;
        bytes += written;
        size -= written;
    }
    return true;
}

static bool send_frame(struct Host* host, HANDLE pipe) {
    static uint8_t packet[16 + FRAME_BYTES];
    EnterCriticalSection(&host->frameLock);
    memcpy(packet, "S23F", 4);
    uint32_t length = FRAME_BYTES;
    memcpy(packet + 4, &length, sizeof(length));
    memcpy(packet + 8, &host->sequence, sizeof(host->sequence));
    memcpy(packet + 16, host->latest, FRAME_BYTES);
    LeaveCriticalSection(&host->frameLock);
    return write_all(pipe, packet, sizeof(packet));
}

static uint64_t frame_count(struct Host* host) {
    EnterCriticalSection(&host->frameLock);
    uint64_t sequence = host->sequence;
    LeaveCriticalSection(&host->frameLock);
    return sequence;
}

static int report_error(const char* stage, const char* reason) {
    printf("S23 error stage=%s reason=%s\n", stage, reason);
    fflush(stdout);
    return 2;
}

static char* utf8(const wchar_t* text) {
    int length = WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, text, -1, NULL, 0, NULL, NULL);
    if (length <= 0) return NULL;
    char* result = malloc((size_t) length);
    if (result && !WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, text, -1, result, length, NULL, NULL)) {
        free(result);
        return NULL;
    }
    return result;
}

int main(void) {
    int argc = 0;
    wchar_t** argv = CommandLineToArgvW(GetCommandLineW(), &argc);
    const char* romPath = NULL;
    const char* savePath = NULL;
    HANDLE framePipe = NULL;
    static struct Host host;
    for (int i = 1; argv && i + 1 < argc; i += 2) {
        char* value = utf8(argv[i + 1]);
        if (!value) return report_error("arguments", "encoding");
        if (!wcscmp(argv[i], L"--rom")) romPath = value;
        else if (!wcscmp(argv[i], L"--save")) savePath = value;
        else if (!wcscmp(argv[i], L"--state")) host.statePath = value;
        else if (!wcscmp(argv[i], L"--script")) host.scriptPath = value;
        else if (!wcscmp(argv[i], L"--port")) host.port = atoi(value);
        else if (!wcscmp(argv[i], L"--frame-handle")) framePipe = (HANDLE) (uintptr_t) strtoull(value, NULL, 10);
        else return report_error("arguments", "unknown");
    }
    if (!romPath || !host.scriptPath || !framePipe || host.port < 1 || host.port > 65535 || !(argc & 1)) {
        return report_error("arguments", "missing");
    }
    WSADATA winsock;
    if (WSAStartup(MAKEWORD(2, 2), &winsock)) return report_error("startup", "winsock");
    mLogSetDefaultLogger(&stderrLogger);

    struct VFile* rom = VFileOpen(romPath, O_RDONLY);
    if (!rom || !GBIsROM(rom)) return report_error("rom", "unsupported");
    size_t romSize = 0;
    uint8_t* romData = read_file(romPath, 8 * 1024 * 1024, &romSize);
    rom->close(rom);
    if (!romData) return report_error("rom", "unreadable");

    struct mCore* core = GBCoreCreate();
    if (!core || !core->init(core)) return report_error("core", "init");
    mCoreInitConfig(core, NULL);
    mCoreConfigSetValue(&core->config, "sgb.borders", "0");
    core->loadConfig(core, &core->config);
    core->opts.videoSync = false;
    core->opts.audioSync = false;
    struct VFile* romMemory = VFileFromConstMemory(romData, romSize);
    if (!romMemory || !core->loadROM(core, romMemory)) return report_error("rom", "rejected");

    host.stride = 256;
    host.pixels = calloc((size_t) 256 * 224, sizeof(*host.pixels));
    if (!host.pixels) return report_error("core", "memory");
    core->setVideoBuffer(core, host.pixels, host.stride);

    /* The working copy stays writable so in-game saves persist in the slot. */
    struct VFile* save = savePath ? VFileOpen(savePath, O_RDWR) : VFileMemChunk(NULL, 0);
    if (!save || !core->loadSave(core, save)) return report_error("save", "rejected");

    InitializeCriticalSection(&host.frameLock);
    QueryPerformanceFrequency(&host.frequency);
    host.timer = CreateWaitableTimerExW(NULL, NULL, 0x00000002 /* high resolution */, TIMER_ALL_ACCESS);
    host.ready = CreateEventW(NULL, TRUE, FALSE, NULL);
    if (!host.ready) return report_error("core", "event");

    struct mScriptContext script;
    mScriptContextInit(&script);
    mScriptContextAttachStdlib(&script);
    mScriptContextRegisterEngines(&script);
    mScriptContextAttachLogger(&script, &stderrLogger);

    static struct mCoreThread thread;
    thread.core = core;
    thread.scriptContext = &script;
    thread.userData = &host;
    thread.resetCallback = on_reset;
    thread.frameCallback = on_frame;
    thread.logger.logger = &stderrLogger;
    if (!mCoreThreadStart(&thread)) return report_error("core", "thread");
    if (WaitForSingleObject(host.ready, 5000) != WAIT_OBJECT_0) return report_error("core", "reset_timeout");

    mCoreThreadRunFunction(&thread, prepare_on_core_thread);
    if (host.failureReason) {
        /* Exiting the process releases the core; nothing has been unpaused. */
        return report_error(host.failureStage, host.failureReason);
    }
    mCoreThreadUnpause(&thread);
    for (int i = 0; frame_count(&host) < 2; ++i) {
        if (i == 500 || mCoreThreadHasCrashed(&thread)) return report_error("core", "no_frames");
        Sleep(10);
    }
    printf("S23 ready width=%d height=%d port=%d\n", GAME_WIDTH, GAME_HEIGHT, host.port);
    fflush(stdout);

    char line[32];
    while (fgets(line, sizeof(line), stdin)) {
        line[strcspn(line, "\r\n")] = '\0';
        if (!strcmp(line, "stop")) break;
        if (strcmp(line, "frame") || mCoreThreadHasCrashed(&thread) || !send_frame(&host, framePipe)) {
            break;
        }
    }

    mCoreThreadEnd(&thread);
    mCoreThreadJoin(&thread);
    mScriptContextDeinit(&script);
    mCoreConfigDeinit(&core->config);
    core->deinit(core);
    CloseHandle(framePipe);
    WSACleanup();
    return 0;
}
