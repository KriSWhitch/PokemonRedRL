#ifndef S29_MGBA_OWNER_ACTION_H
#define S29_MGBA_OWNER_ACTION_H

#include "action-sequencer.h"

struct mCoreThread;

struct s29_mgba_owner {
    struct mCoreThread *thread;
    void *host_context;
    bool (*is_session_current)(void *host_context, uint64_t epoch);
    uint64_t (*clock_ms)(void *host_context);
};

/* Call only on the paused owner thread. A successful result is diagnostic only. */
enum s29_action_status s29_execute_mgba_owner_action(
    struct s29_mgba_owner *owner, struct s29_action_session *session,
    uint64_t epoch, uint64_t action_id, unsigned key, unsigned press_frames,
    uint64_t budget_ms, struct s29_action_result *result);

/* Diagnostic refusal only; never returns sampled facts or qualified evidence. */
enum s29_action_status s29_mgba_action_then_refusal(
    struct s29_mgba_owner *owner, struct s29_action_session *session,
    uint64_t epoch, uint64_t action_id, unsigned key, unsigned press_frames,
    uint64_t budget_ms, struct s29_action_result *result);

#endif
