#include "mgba-owner-action.h"

#include <mgba/core/core.h>
#include <mgba/core/thread.h>
#include <string.h>

struct adapter {
    struct s29_mgba_owner *owner;
    struct mCoreThread *thread;
    struct mCore *core;
    unsigned expected_keys;
};

static bool is_current(void *opaque, uint64_t epoch) {
    struct adapter *adapter = opaque;
    struct s29_mgba_owner *owner = adapter->owner;
    return owner->thread == adapter->thread && owner->thread->core == adapter->core &&
        mCoreThreadGet() == owner->thread &&
        mCoreThreadIsPaused(owner->thread) &&
        owner->is_session_current(owner->host_context, epoch);
}

static uint64_t clock_ms(void *opaque) {
    struct adapter *adapter = opaque;
    return adapter->owner->clock_ms(adapter->owner->host_context);
}

static uint64_t frame_count(void *opaque) {
    struct adapter *adapter = opaque;
    return adapter->core->frameCounter(adapter->core);
}

static bool set_keys(void *opaque, unsigned keys) {
    struct adapter *adapter = opaque;
    if (adapter->core->getKeys(adapter->core) != adapter->expected_keys) return false;
    adapter->core->setKeys(adapter->core, keys);
    adapter->expected_keys = keys;
    return adapter->core->getKeys(adapter->core) == keys;
}

static bool advance_frame(void *opaque) {
    struct adapter *adapter = opaque;
    adapter->core->runFrame(adapter->core);
    return true;
}

enum s29_action_status s29_execute_mgba_owner_action(
    struct s29_mgba_owner *owner, struct s29_action_session *session,
    uint64_t epoch, uint64_t action_id, unsigned key, unsigned press_frames,
    uint64_t budget_ms, struct s29_action_result *result) {
    if (result) memset(result, 0, sizeof(*result));
    if (!owner || !session || !result || !owner->thread || !owner->thread->core ||
        !owner->is_session_current || !owner->clock_ms)
        return S29_ACTION_REJECTED;
    struct mCore *core = owner->thread->core;
    if (!core->getKeys || !core->setKeys || !core->frameCounter || !core->runFrame)
        return S29_ACTION_REJECTED;
    struct adapter adapter = { owner, owner->thread, core, 0 };
    if (!is_current(&adapter, epoch) || core->getKeys(core) != 0) {
        session->invalidated = true;
        return S29_ACTION_UNCERTAIN;
    }
    struct s29_driver driver = {
        &adapter, is_current, clock_ms, frame_count, set_keys, advance_frame, UINT32_MAX
    };
    return s29_execute_action(session, &driver, epoch, action_id, key, press_frames, budget_ms, result);
}

enum s29_action_status s29_mgba_action_then_refusal(
    struct s29_mgba_owner *owner, struct s29_action_session *session,
    uint64_t epoch, uint64_t action_id, unsigned key, unsigned press_frames,
    uint64_t budget_ms, struct s29_action_result *result) {
    if (result) memset(result, 0, sizeof(*result));
    if (!owner || !session || !result || !owner->thread || !owner->thread->core ||
        !owner->clock_ms || !owner->is_session_current ||
        !owner->thread->core->captureProgressEvidence)
        return S29_ACTION_REJECTED;

    struct mCoreThread *thread = owner->thread;
    struct mCore *core = thread->core;
    uint64_t start = owner->clock_ms(owner->host_context);
    enum s29_action_status action = s29_execute_mgba_owner_action(
        owner, session, epoch, action_id, key, press_frames, budget_ms, result);
    if (action != S29_ACTION_SETTLED_UNQUALIFIED) return action;

    struct adapter adapter = { owner, thread, core, 0 };
    session->in_progress = true;
    uint64_t before = owner->clock_ms(owner->host_context);
    if (before < start || before - start >= budget_ms ||
        !is_current(&adapter, epoch) || adapter.core->getKeys(adapter.core) != 0 ||
        adapter.core->frameCounter(adapter.core) != result->settled_frame)
        goto uncertain;
    struct mCoreProgressEvidence ignored = { 0 };
    const char *reason = NULL;
    enum mCoreProgressEvidenceStatus capture = adapter.core->captureProgressEvidence(
        adapter.core, S29_DIAGNOSTIC_READ_MAP_ID,
        (uint32_t) (budget_ms - (before - start)), &ignored, &reason);
    memset(&ignored, 0, sizeof(ignored));
    uint64_t after = owner->clock_ms(owner->host_context);
    if (capture != mCORE_PROGRESS_EVIDENCE_UNSUPPORTED ||
        after < before || after - start >= budget_ms ||
        !is_current(&adapter, epoch) || adapter.core->getKeys(adapter.core) != 0 ||
        adapter.core->frameCounter(adapter.core) != result->settled_frame)
        goto uncertain;
    result->capture_frame = adapter.core->frameCounter(adapter.core);
    result->capture_refused_unsupported = true;
    session->in_progress = false;
    return S29_ACTION_SETTLED_UNQUALIFIED;

uncertain:
    session->invalidated = true;
    session->in_progress = false;
    memset(result, 0, sizeof(*result));
    return S29_ACTION_UNCERTAIN;
}
