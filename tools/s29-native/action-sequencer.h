#ifndef S29_ACTION_SEQUENCER_H
#define S29_ACTION_SEQUENCER_H

#include <stdbool.h>
#include <stddef.h>
#include <stdint.h>

#define S29_DIAGNOSTIC_READ_MAP_ID "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"

/* Experimental fixture only: none of these callbacks attests a real host. */
struct s29_driver {
    void *context;
    bool (*is_current)(void *context, uint64_t epoch);
    uint64_t (*clock_ms)(void *context);
    uint64_t (*frame_count)(void *context);
    bool (*set_keys)(void *context, unsigned keys);
    bool (*advance_frame)(void *context);
    uint64_t maximum_frame;
};

struct s29_action_session {
    uint64_t epoch;
    uint64_t last_action_id;
    uint64_t last_settled_frame;
    bool has_last_settled_frame;
    bool invalidated;
    bool in_progress;
};

struct s29_action_result {
    uint64_t epoch;
    uint64_t action_id;
    uint64_t release_frame;
    uint64_t settled_frame;
    uint64_t capture_frame;
    bool capture_refused_unsupported;
};

enum s29_action_status {
    S29_ACTION_REJECTED,
    S29_ACTION_UNCERTAIN,
    S29_ACTION_SETTLED_UNQUALIFIED
};

/* The caller serializes access and destroys its owned host after uncertainty. */
enum s29_action_status s29_execute_action(
    struct s29_action_session *session, const struct s29_driver *driver,
    uint64_t epoch, uint64_t action_id, unsigned key, unsigned press_frames,
    uint64_t budget_ms, struct s29_action_result *result);

bool s29_format_diagnostic(const struct s29_action_result *result, char *buffer, size_t capacity);
bool s29_format_capture_refusal(const struct s29_action_result *result, char *buffer, size_t capacity);

#endif
