#include <windows.h>
#include <mgba/core/config.h>
#include <mgba/core/core.h>
#include <mgba/core/serialize.h>
#include <mgba/core/thread.h>
#include <mgba/gb/core.h>
#include <mgba/internal/gb/gb.h>
#include <mgba/internal/gb/serialize.h>
#include <mgba/script.h>
#include <mgba/script/context.h>
#include <mgba-util/vfs.h>
#include <stdint.h>
#include <stddef.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <zlib.h>

struct Probe {
    HANDLE initialized;
    LONG ownerAtReset;
    LONG ownerAtFrame;
    LONG frames;
    LONG validScript;
    LONG rejectedScript;
    LONG rejectedRuntimeError;
    LONG unsafeLibrariesPresent;
    LONG validState;
    LONG rejectedState;
    LONG acceptedRomCrcMismatch;
    LONG crcGuardAccepted;
    LONG crcGuardRejected;
    LONG validPngState;
    LONG rejectedTruncatedPng;
    LONG acceptedCorruptPng;
};

static bool matching_rom_crc(struct mCore* core, const uint8_t* state, size_t size) {
    size_t offset = offsetof(struct GBSerializedState, romCrc32);
    if (size < sizeof(struct GBSerializedState)) return false;
    uint32_t savedCrc = (uint32_t) state[offset] |
                        ((uint32_t) state[offset + 1] << 8) |
                        ((uint32_t) state[offset + 2] << 16) |
                        ((uint32_t) state[offset + 3] << 24);
    return savedCrc == ((struct GB*) core->board)->romCrc32;
}

static void on_reset(struct mCoreThread* thread) {
    struct Probe* probe = thread->userData;
    probe->ownerAtReset = mCoreThreadGet() == thread;
    mCoreThreadPauseFromThread(thread);
    SetEvent(probe->initialized);
}

static void on_frame(struct mCoreThread* thread) {
    struct Probe* probe = thread->userData;
    InterlockedIncrement(&probe->frames);
}

static void run_frame(struct mCoreThread* thread) {
    struct Probe* probe = thread->userData;
    static const char valid[] = "s23_probe = 42\n";
    static const char verify[] = "assert(s23_probe == 42)\n";
    static const char invalid[] = "return )\n";
    static const char failing[] = "error('expected runtime error')\n";
    static const char unsafe[] = "assert(io.open and os.execute and package.loadlib and debug.getregistry)\n";
    probe->ownerAtFrame = mCoreThreadGet() == thread;
    struct VFile* good = VFileFromConstMemory(valid, sizeof(valid) - 1);
    struct VFile* check = VFileFromConstMemory(verify, sizeof(verify) - 1);
    struct VFile* bad = VFileFromConstMemory(invalid, sizeof(invalid) - 1);
    struct VFile* failure = VFileFromConstMemory(failing, sizeof(failing) - 1);
    struct VFile* unsafeCheck = VFileFromConstMemory(unsafe, sizeof(unsafe) - 1);
    if (good && check && bad && failure && unsafeCheck) {
        probe->validScript = mScriptContextLoadVF(thread->scriptContext, "valid.lua", good) &&
                             mScriptContextLoadVF(thread->scriptContext, "verify.lua", check);
        probe->rejectedScript = !mScriptContextLoadVF(thread->scriptContext, "invalid.lua", bad);
        probe->rejectedRuntimeError = !mScriptContextLoadVF(thread->scriptContext, "failing.lua", failure);
        probe->unsafeLibrariesPresent = mScriptContextLoadVF(thread->scriptContext, "unsafe.lua", unsafeCheck);
    }
    if (good) good->close(good);
    if (check) check->close(check);
    if (bad) bad->close(bad);
    if (failure) failure->close(failure);
    if (unsafeCheck) unsafeCheck->close(unsafeCheck);
    thread->core->runFrame(thread->core);
    struct VFile* state = VFileMemChunk(NULL, 0);
    static const char invalidState[] = "bad";
    struct VFile* badState = VFileFromConstMemory(invalidState, sizeof(invalidState) - 1);
    if (state && badState) {
        thread->core->busWrite8(thread->core, 0xc123, 0x37);
        bool saved = thread->core->busRead8(thread->core, 0xc123) == 0x37 &&
                     mCoreSaveStateNamed(thread->core, state, 0);
        thread->core->busWrite8(thread->core, 0xc123, 0x6a);
        probe->validState = saved && thread->core->busRead8(thread->core, 0xc123) == 0x6a &&
                            state->seek(state, 0, SEEK_SET) == 0 &&
                            mCoreLoadStateNamed(thread->core, state, 0) &&
                            thread->core->busRead8(thread->core, 0xc123) == 0x37;
        probe->rejectedState = !mCoreLoadStateNamed(thread->core, badState, 0);
        ssize_t size = state->size(state);
        if (size >= (ssize_t) sizeof(struct GBSerializedState) && size <= 1024 * 1024) {
            uint8_t* data = malloc((size_t) size);
            if (data && state->seek(state, 0, SEEK_SET) == 0 &&
                state->read(state, data, (size_t) size) == size) {
                probe->crcGuardAccepted = matching_rom_crc(thread->core, data, (size_t) size) &&
                                          !matching_rom_crc(thread->core, data, 3);
                data[offsetof(struct GBSerializedState, romCrc32)] ^= 1;
                probe->crcGuardRejected = !matching_rom_crc(thread->core, data, (size_t) size);
                struct VFile* mismatch = VFileFromConstMemory(data, (size_t) size);
                if (mismatch) {
                    probe->acceptedRomCrcMismatch = mCoreLoadStateNamed(thread->core, mismatch, 0);
                    mismatch->close(mismatch);
                }
            }
            free(data);
        }
    }
    if (state) state->close(state);
    if (badState) badState->close(badState);

    struct VFile* png = VFileMemChunk(NULL, 0);
    if (png) {
        thread->core->busWrite8(thread->core, 0xc123, 0x31);
        bool saved = mCoreSaveStateNamed(thread->core, png, SAVESTATE_SCREENSHOT);
        ssize_t size = png->size(png);
        if (saved && size > 16 && size <= 1024 * 1024) {
            uint8_t* data = malloc((size_t) size);
            if (data && png->seek(png, 0, SEEK_SET) == 0 &&
                png->read(png, data, (size_t) size) == size) {
                thread->core->busWrite8(thread->core, 0xc123, 0x61);
                struct VFile* validPng = VFileFromConstMemory(data, (size_t) size);
                struct VFile* truncatedPng = VFileFromConstMemory(data, (size_t) size - 16);
                if (validPng && truncatedPng) {
                    probe->validPngState = mCoreLoadStateNamed(thread->core, validPng, 0) &&
                        thread->core->busRead8(thread->core, 0xc123) == 0x31;
                    probe->rejectedTruncatedPng = !mCoreLoadStateNamed(thread->core, truncatedPng, 0);
                }
                if (validPng) validPng->close(validPng);
                if (truncatedPng) truncatedPng->close(truncatedPng);
                for (size_t pos = 8; pos + 12 <= (size_t) size;) {
                    uint32_t length = ((uint32_t) data[pos] << 24) |
                                      ((uint32_t) data[pos + 1] << 16) |
                                      ((uint32_t) data[pos + 2] << 8) | data[pos + 3];
                    if (length > (size_t) size - pos - 12) break;
                    if (length >= 6 && !memcmp(data + pos + 4, "gbAs", 4)) {
                        data[pos + 8 + length - 1] ^= 1;
                        uLong crc = crc32(0, Z_NULL, 0);
                        crc = crc32(crc, data + pos + 4, 4 + length);
                        for (size_t i = 0; i < 4; ++i)
                            data[pos + 8 + length + i] = (uint8_t) (crc >> (24 - 8 * i));
                        size_t stateSize = thread->core->stateSize(thread->core);
                        uint8_t* unpacked = malloc(stateSize);
                        if (unpacked) {
                            uLongf unpackedSize = stateSize;
                            int result = uncompress(unpacked, &unpackedSize, data + pos + 8, length);
                            struct VFile* corrupt = VFileFromConstMemory(data, (size_t) size);
                            if (corrupt) {
                                probe->acceptedCorruptPng = result == Z_DATA_ERROR &&
                                    mCoreLoadStateNamed(thread->core, corrupt, 0);
                                corrupt->close(corrupt);
                            }
                            free(unpacked);
                        }
                        break;
                    }
                    pos += (size_t) length + 12;
                }
            }
            free(data);
        }
        png->close(png);
    }
}

int main(int argc, char** argv) {
    if (argc != 2) return 11;
    char* end = NULL;
    unsigned long long rawHandle = strtoull(argv[1], &end, 10);
    if (!rawHandle || !end || *end) return 12;
    HANDLE framePipe = (HANDLE) (uintptr_t) rawHandle;
    struct mCore* core = GBCoreCreate();
    if (!core || !core->init(core)) return 1;
    mCoreInitConfig(core, NULL);
    core->opts.videoSync = false;
    core->opts.audioSync = false;

    struct VFile* rom = VFileMemChunk(NULL, 32768);
    if (!rom) return 2;
    GBSynthesizeROM(rom);
    if (!core->loadROM(core, rom)) return 3;

    unsigned width, height;
    core->baseVideoSize(core, &width, &height);
    if (!width || !height || width > 1024 || height > 1024) return 4;
    size_t count = (size_t) width * height;
    mColor* pixels = calloc(count, sizeof(*pixels));
    if (!pixels) return 5;
    core->setVideoBuffer(core, pixels, width);

    struct Probe probe = { 0 };
    probe.initialized = CreateEventW(NULL, TRUE, FALSE, NULL);
    if (!probe.initialized) return 6;
    struct mCoreThread thread = { 0 };
    struct mScriptContext script;
    mScriptContextInit(&script);
    mScriptContextRegisterEngines(&script);
    thread.core = core;
    thread.scriptContext = &script;
    thread.userData = &probe;
    thread.resetCallback = on_reset;
    thread.frameCallback = on_frame;
    if (!mCoreThreadStart(&thread)) return 7;
    if (WaitForSingleObject(probe.initialized, 5000) != WAIT_OBJECT_0) return 8;
    if (!probe.ownerAtReset || !mCoreThreadIsPaused(&thread)) return 9;
    mCoreThreadRunFunction(&thread, run_frame);

    unsigned currentWidth, currentHeight;
    core->currentVideoSize(core, &currentWidth, &currentHeight);
    size_t changed = 0;
    if (currentWidth <= width && currentHeight <= height) {
        for (size_t y = 0; y < currentHeight; ++y) {
            for (size_t x = 0; x < currentWidth; ++x) {
                if (pixels[y * width + x]) ++changed;
            }
        }
    }
    int passed = probe.ownerAtFrame && probe.frames > 0 && changed > 0 &&
                 probe.validScript && probe.rejectedScript && probe.rejectedRuntimeError &&
                 probe.unsafeLibrariesPresent &&
                 probe.validState && probe.rejectedState &&
                 probe.acceptedRomCrcMismatch &&
                 probe.crcGuardAccepted && probe.crcGuardRejected &&
                 probe.validPngState && probe.rejectedTruncatedPng && probe.acceptedCorruptPng;
    if (sizeof(mColor) != 4 || currentWidth != 160 || currentHeight != 144) {
        passed = 0;
    } else {
        uint8_t row[160 * 3];
        for (size_t y = 0; y < currentHeight; ++y) {
            for (size_t x = 0; x < currentWidth; ++x) {
                uint32_t color = pixels[y * width + x];
                row[x * 3] = color & 0xff;
                row[x * 3 + 1] = (color >> 8) & 0xff;
                row[x * 3 + 2] = (color >> 16) & 0xff;
            }
            DWORD written = 0;
            if (!WriteFile(framePipe, row, sizeof(row), &written, NULL) || written != sizeof(row)) {
                passed = 0;
                break;
            }
        }
    }
    CloseHandle(framePipe);
    printf("owner_reset=%ld owner_frame=%ld callbacks=%ld visible_pixels=%zu buffer=%ux%u current=%ux%u lua=%ld rejected_lua=%ld rejected_runtime_error=%ld unsafe_libraries_present=%ld state=%ld rejected_state=%ld accepted_rom_crc_mismatch=%ld crc_guard_accepted=%ld crc_guard_rejected=%ld png_state=%ld rejected_truncated_png=%ld accepted_corrupt_png=%ld\n",
           (long) probe.ownerAtReset, (long) probe.ownerAtFrame, (long) probe.frames,
           changed, width, height, currentWidth, currentHeight,
           (long) probe.validScript, (long) probe.rejectedScript,
           (long) probe.rejectedRuntimeError,
           (long) probe.unsafeLibrariesPresent,
           (long) probe.validState, (long) probe.rejectedState,
           (long) probe.acceptedRomCrcMismatch,
           (long) probe.crcGuardAccepted, (long) probe.crcGuardRejected,
           (long) probe.validPngState, (long) probe.rejectedTruncatedPng,
           (long) probe.acceptedCorruptPng);
    Sleep(1500);

    mCoreThreadEnd(&thread);
    mCoreThreadJoin(&thread);
    CloseHandle(probe.initialized);
    mScriptContextDeinit(&script);
    mCoreConfigDeinit(&core->config);
    core->deinit(core);
    free(pixels);
    return passed ? 0 : 10;
}
