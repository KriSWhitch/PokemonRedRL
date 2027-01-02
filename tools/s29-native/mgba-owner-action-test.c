#include "mgba-owner-action.h"

#ifdef NDEBUG
#undef NDEBUG
#endif
#include <assert.h>
#include <mgba/core/core.h>
#include <mgba/core/thread.h>

static struct mCoreThread *current_thread;
static bool paused;
static uint64_t epoch;
static uint64_t ticks;
static uint32_t keys;
static uint32_t frame;
static unsigned reset_at_frame;
static enum mCoreProgressEvidenceStatus capture_status;
static unsigned capture_calls;
static uint32_t capture_frame;
static bool capture_map_matches;
static bool reset_during_capture;

struct mCoreThread *mCoreThreadGet(void) { return current_thread; }
bool mCoreThreadIsPaused(struct mCoreThread *thread) { return paused && thread == current_thread; }
static bool session_current(void *unused, uint64_t expected) { (void) unused; return epoch == expected; }
static uint64_t get_time(void *unused) { (void) unused; return ticks; }
static uint32_t get_keys(struct mCore *core) { (void) core; return keys; }
static void set_keys(struct mCore *core, uint32_t value) { (void) core; keys = value; }
static uint32_t get_frame(const struct mCore *core) { (void) core; return frame; }
static void run_frame(struct mCore *core) {
    (void) core;
    ++frame;
    ++ticks;
    if (frame == reset_at_frame) ++epoch;
}
static enum mCoreProgressEvidenceStatus capture(
    struct mCore *core, const char *map, uint32_t budget,
    struct mCoreProgressEvidence *evidence, const char **reason) {
    (void) core;
    (void) budget;
    (void) evidence;
    (void) reason;
    ++capture_calls;
    capture_frame = frame;
    capture_map_matches = !strcmp(map, S29_DIAGNOSTIC_READ_MAP_ID);
    if (reset_during_capture) ++epoch;
    return capture_status;
}

int main(void) {
    struct mCore core = { 0 };
    core.getKeys = get_keys;
    core.setKeys = set_keys;
    core.frameCounter = get_frame;
    core.runFrame = run_frame;
    core.captureProgressEvidence = capture;
    struct mCoreThread thread = { 0 };
    thread.core = &core;
    struct s29_mgba_owner owner = { &thread, NULL, session_current, get_time };
    struct s29_action_session session = { .epoch = 7 };
    struct s29_action_result result = { 0 };

    epoch = 7;
    paused = true;
    current_thread = &thread;
    assert(s29_execute_mgba_owner_action(&owner, &session, 7, 1, 1, 2, 5000, &result)
        == S29_ACTION_SETTLED_UNQUALIFIED);
    assert(keys == 0 && result.release_frame == 2 && result.settled_frame == 3);

    session = (struct s29_action_session) { .epoch = 7 };
    current_thread = NULL;
    assert(s29_execute_mgba_owner_action(&owner, &session, 7, 1, 1, 2, 5000, &result)
        == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id);

    current_thread = &thread;
    paused = false;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_mgba_owner_action(&owner, &session, 7, 1, 1, 2, 5000, &result)
        == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id);

    paused = true;
    keys = 2;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_mgba_owner_action(&owner, &session, 7, 1, 1, 2, 5000, &result)
        == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && keys == 2);

    keys = 0;
    frame = UINT32_MAX - 1;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_mgba_owner_action(&owner, &session, 7, 1, 1, 1, 5000, &result)
        == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && keys == 0 && frame == UINT32_MAX - 1);

    keys = 0;
    frame = 0;
    reset_at_frame = 1;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_mgba_owner_action(&owner, &session, 7, 1, 1, 2, 5000, &result)
        == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id);

    keys = 0;
    frame = 0;
    epoch = 7;
    reset_at_frame = 0;
    capture_calls = 0;
    capture_status = mCORE_PROGRESS_EVIDENCE_UNSUPPORTED;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_mgba_action_then_refusal(&owner, &session, 7, 1, 1, 2, 5000, &result)
        == S29_ACTION_SETTLED_UNQUALIFIED);
    assert(capture_calls == 1 && capture_frame == 3 && result.settled_frame == 3);
    assert(capture_map_matches && result.capture_refused_unsupported && result.capture_frame == 3);
    char refusal[512];
    assert(s29_format_capture_refusal(&result, refusal, sizeof(refusal)));
    assert(!strcmp(refusal,
        "{\"version\":3,\"status\":\"settled_unqualified\",\"epoch\":7,\"action_id\":1,"
        "\"release_frame\":2,\"settled_frame\":3,\"capture_status\":\"unsupported\","
        "\"capture_frame\":3,\"read_map_id\":\"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1\"}"));
    result.capture_frame = 4;
    assert(!s29_format_capture_refusal(&result, refusal, sizeof(refusal)));
    assert(refusal[0] == '\0');

    keys = 0;
    frame = 0;
    capture_status = mCORE_PROGRESS_EVIDENCE_AVAILABLE;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_mgba_action_then_refusal(&owner, &session, 7, 1, 1, 2, 5000, &result)
        == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id);

    keys = 0;
    frame = 0;
    capture_status = mCORE_PROGRESS_EVIDENCE_UNSUPPORTED;
    reset_during_capture = true;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_mgba_action_then_refusal(&owner, &session, 7, 1, 1, 2, 5000, &result)
        == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id);
    return 0;
}
