#ifndef _WIN32_WINNT
#define _WIN32_WINNT 0x0600
#endif

#include "mgba-owner-action.h"

#include <winsock2.h>
#include <windows.h>
#include <shellapi.h>
#include <mgba/core/config.h>
#include <mgba/core/core.h>
#include <mgba/core/log.h>
#include <mgba/core/thread.h>
#include <mgba/gb/core.h>
#include <mgba/gb/interface.h>
#include <mgba/internal/gb/gb.h>
#include <mgba-util/vfs.h>
#include <errno.h>
#include <fcntl.h>
#include <io.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <wchar.h>

#define MAX_ROM_BYTES (8 * 1024 * 1024)
#define MAX_ACTIONS 4096

struct host {
    HANDLE ready;
    struct s29_action_session session;
    struct s29_action_result result;
    enum s29_action_status status;
    uint64_t action_id;
    unsigned key;
    unsigned frames;
    uint64_t budget;
    unsigned resets;
};

static void log_to_stderr(struct mLogger *logger, int category, enum mLogLevel level,
                          const char *format, va_list args) {
    (void) logger;
    if (!(level & (mLOG_FATAL | mLOG_ERROR | mLOG_WARN))) return;
    fprintf(stderr, "%s: ", mLogCategoryName(category));
    vfprintf(stderr, format, args);
    fputc('\n', stderr);
    fflush(stderr);
}

static struct mLogger logger = { .log = log_to_stderr };

static void on_reset(struct mCoreThread *thread) {
    struct host *host = thread->userData;
    if (++host->resets != 1) host->session.invalidated = true;
    mCoreThreadPauseFromThread(thread);
    SetEvent(host->ready);
}

static bool session_current(void *opaque, uint64_t epoch) {
    struct host *host = opaque;
    return host->resets == 1 && !host->session.invalidated && epoch == host->session.epoch;
}

static uint64_t clock_ms(void *opaque) {
    (void) opaque;
    return GetTickCount64();
}

static void on_owner(struct mCoreThread *thread) {
    struct host *host = thread->userData;
    struct s29_mgba_owner owner = { thread, host, session_current, clock_ms };
    host->status = s29_mgba_action_then_refusal(
        &owner, &host->session, 1, host->action_id, host->key, host->frames,
        host->budget, &host->result);
}

static bool parse_number(const char **cursor, uint64_t *value, char terminator) {
    const char *start = *cursor;
    if (*start < '0' || *start > '9') return false;
    errno = 0;
    char *end;
    unsigned long long parsed = strtoull(start, &end, 10);
    if (errno == ERANGE || *end != terminator) return false;
    *value = parsed;
    *cursor = end + 1;
    return true;
}

static bool parse_action(const char *line, struct host *host) {
    if (line[0] != 'A' || line[1] != ' ') return false;
    const char *cursor = line + 2;
    uint64_t action, key, frames, budget;
    if (!parse_number(&cursor, &action, ' ') || !parse_number(&cursor, &key, ' ') ||
        !parse_number(&cursor, &frames, ' ') || !parse_number(&cursor, &budget, '\n') ||
        *cursor != '\0' || !action || !key || key > 128 || (key & (key - 1)) ||
        !frames || frames > 60 || !budget || budget > 5000) return false;
    host->action_id = action;
    host->key = (unsigned) key;
    host->frames = (unsigned) frames;
    host->budget = budget;
    return true;
}

static uint8_t *read_rom(HANDLE file, size_t *length) {
    LARGE_INTEGER size;
    if (!GetFileSizeEx(file, &size) || size.QuadPart <= 0 || size.QuadPart > MAX_ROM_BYTES)
        return NULL;
    uint8_t *bytes = malloc((size_t) size.QuadPart);
    if (!bytes) return NULL;
    DWORD read = 0;
    if (!ReadFile(file, bytes, (DWORD) size.QuadPart, &read, NULL) ||
        read != (DWORD) size.QuadPart) {
        free(bytes);
        return NULL;
    }
    *length = (size_t) size.QuadPart;
    return bytes;
}

int main(void) {
    int argc = 0;
    wchar_t **argv = CommandLineToArgvW(GetCommandLineW(), &argc);
    bool synthetic = argv && argc == 2 && !wcscmp(argv[1], L"--synthetic");
    if (!argv || (!synthetic && (argc != 3 || wcscmp(argv[1], L"--rom")))) {
        fprintf(stderr, "expected --rom <isolated-copy> or --synthetic\n");
        return 1;
    }
    HANDLE file = synthetic ? INVALID_HANDLE_VALUE :
        CreateFileW(argv[2], GENERIC_READ, FILE_SHARE_READ, NULL, OPEN_EXISTING,
                    FILE_ATTRIBUTE_NORMAL, NULL);
    LocalFree(argv);
    if (!synthetic && file == INVALID_HANDLE_VALUE) {
        fprintf(stderr, "cannot open isolated ROM copy\n");
        return 2;
    }
    size_t rom_length = 0;
    uint8_t *rom_bytes = synthetic ? NULL : read_rom(file, &rom_length);
    if (!synthetic && !rom_bytes) {
        fprintf(stderr, "cannot read bounded ROM copy\n");
        return 3;
    }
    mLogSetDefaultLogger(&logger);
    struct mCore *core = GBCoreCreate();
    if (!core || !core->init(core)) return 4;
    mCoreInitConfig(core, NULL);
    core->opts.videoSync = false;
    core->opts.audioSync = false;
    core->opts.rewindEnable = false;
    mColor *pixels = calloc(256 * 224, sizeof(*pixels));
    if (!pixels) return 5;
    core->setVideoBuffer(core, pixels, 256);
    struct VFile *rom = synthetic ? VFileMemChunk(NULL, 32768) :
        VFileFromConstMemory(rom_bytes, rom_length);
    if (synthetic && rom) GBSynthesizeROM(rom);
    if (!rom || !GBIsROM(rom) || !core->loadROM(core, rom)) {
        fprintf(stderr, "ROM rejected\n");
        return 6;
    }
    struct VFile *save = VFileMemChunk(NULL, 0);
    if (!save || !core->loadSave(core, save)) {
        fprintf(stderr, "memory-only save rejected\n");
        return 7;
    }
    struct host host = { 0 };
    host.ready = CreateEventW(NULL, TRUE, FALSE, NULL);
    host.session.epoch = 1;
    if (!host.ready) return 8;
    struct mCoreThread thread = { 0 };
    thread.core = core;
    thread.userData = &host;
    thread.resetCallback = on_reset;
    if (!mCoreThreadStart(&thread) || WaitForSingleObject(host.ready, 5000) != WAIT_OBJECT_0) {
        fprintf(stderr, "owner initialization failed\n");
        return 9;
    }
    if (_setmode(_fileno(stdin), _O_BINARY) < 0 || _setmode(_fileno(stdout), _O_BINARY) < 0 ||
        fputs("S29-READY 3\n", stdout) < 0 || fflush(stdout)) return 10;

    char line[128];
    int exit_code = 0;
    for (unsigned count = 0; count < MAX_ACTIONS && fgets(line, sizeof(line), stdin); ++count) {
        if (!strcmp(line, "Q\n")) break;
        if (!parse_action(line, &host)) {
            fprintf(stderr, "invalid diagnostic action\n");
            exit_code = 11;
            break;
        }
        mCoreThreadRunFunction(&thread, on_owner);
        if (host.status != S29_ACTION_SETTLED_UNQUALIFIED) {
            fprintf(stderr, "diagnostic action refused or uncertain\n");
            exit_code = 12;
            break;
        }
        char response[256];
        if (!s29_format_capture_refusal(&host.result, response, sizeof(response)) ||
            printf("%s\n", response) < 0 || fflush(stdout)) {
            fprintf(stderr, "diagnostic response failed\n");
            exit_code = 13;
            break;
        }
    }
    mCoreThreadEnd(&thread);
    mCoreThreadJoin(&thread);
    CloseHandle(host.ready);
    mCoreConfigDeinit(&core->config);
    core->deinit(core);
    free(pixels);
    free(rom_bytes);
    if (file != INVALID_HANDLE_VALUE) CloseHandle(file);
    return exit_code;
}
