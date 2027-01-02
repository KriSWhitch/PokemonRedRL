#ifndef _WIN32_WINNT
#define _WIN32_WINNT 0x0600
#endif

#include "mgba-owner-action.h"

#include <winsock2.h>
#include <windows.h>
#include <mgba/core/config.h>
#include <mgba/core/core.h>
#include <mgba/core/thread.h>
#include <mgba/gb/core.h>
#include <mgba/internal/gb/gb.h>
#include <mgba-util/vfs.h>
#include <stdio.h>
#include <stdlib.h>

struct probe {
    HANDLE ready;
    struct s29_action_session session;
    struct s29_action_result result;
    enum s29_action_status status;
};

static void on_reset(struct mCoreThread *thread) {
    struct probe *probe = thread->userData;
    mCoreThreadPauseFromThread(thread);
    SetEvent(probe->ready);
}

static bool session_current(void *opaque, uint64_t epoch) {
    struct probe *probe = opaque;
    return !probe->session.invalidated && epoch == probe->session.epoch;
}

static uint64_t clock_ms(void *opaque) {
    (void) opaque;
    return GetTickCount64();
}

static void on_owner(struct mCoreThread *thread) {
    struct probe *probe = thread->userData;
    struct s29_mgba_owner owner = { thread, probe, session_current, clock_ms };
    probe->status = s29_mgba_action_then_refusal(
        &owner, &probe->session, 7, 1, 1, 2, 5000, &probe->result);
}

int main(void) {
    struct mCore *core = GBCoreCreate();
    if (!core || !core->init(core)) return 1;
    mCoreInitConfig(core, NULL);
    core->opts.videoSync = false;
    core->opts.audioSync = false;
    mColor *pixels = calloc(256 * 224, sizeof(*pixels));
    if (!pixels) return 2;
    core->setVideoBuffer(core, pixels, 256);

    struct VFile *rom = VFileMemChunk(NULL, 32768);
    if (!rom) return 3;
    GBSynthesizeROM(rom);
    if (!core->loadROM(core, rom)) return 4;

    struct probe probe = { 0 };
    probe.ready = CreateEventW(NULL, TRUE, FALSE, NULL);
    probe.session.epoch = 7;
    if (!probe.ready) return 5;
    struct mCoreThread thread = { 0 };
    thread.core = core;
    thread.userData = &probe;
    thread.resetCallback = on_reset;
    if (!mCoreThreadStart(&thread)) return 6;
    if (WaitForSingleObject(probe.ready, 5000) != WAIT_OBJECT_0) return 7;
    mCoreThreadRunFunction(&thread, on_owner);
    mCoreThreadEnd(&thread);
    mCoreThreadJoin(&thread);

    bool passed = probe.status == S29_ACTION_SETTLED_UNQUALIFIED &&
        probe.result.epoch == 7 && probe.result.action_id == 1 &&
        probe.result.settled_frame == probe.result.release_frame + 1 &&
        !probe.session.invalidated;
    printf("synthetic core owner action: %s\n", passed ? "passed" : "failed");
    CloseHandle(probe.ready);
    mCoreConfigDeinit(&core->config);
    core->deinit(core);
    free(pixels);
    return passed ? 0 : 8;
}
