#include "action-sequencer.h"

#include <inttypes.h>
#include <stddef.h>
#include <stdio.h>
#include <string.h>

static bool still_current(
    const struct s29_driver *driver, uint64_t epoch,
    uint64_t start, uint64_t budget, uint64_t *previous_time) {
    if (!driver->is_current(driver->context, epoch)) return false;
    uint64_t now = driver->clock_ms(driver->context);
    if (now < *previous_time || now - start >= budget) return false;
    *previous_time = now;
    return true;
}

static bool next_frame(
    const struct s29_driver *driver, uint64_t epoch,
    uint64_t start, uint64_t budget, uint64_t *previous_time,
    uint64_t *frame) {
    if (*frame == UINT64_MAX || !driver->advance_frame(driver->context) ||
        !still_current(driver, epoch, start, budget, previous_time)) return false;
    uint64_t next = driver->frame_count(driver->context);
    if (next != *frame + 1 ||
        !still_current(driver, epoch, start, budget, previous_time)) return false;
    *frame = next;
    return true;
}

enum s29_action_status s29_execute_action(
    struct s29_action_session *session, const struct s29_driver *driver,
    uint64_t epoch, uint64_t action_id, unsigned key, unsigned press_frames,
    uint64_t budget_ms, struct s29_action_result *result) {
    if (result) memset(result, 0, sizeof(*result));
    if (!session || !driver || !result || !driver->is_current || !driver->clock_ms ||
        !driver->frame_count || !driver->set_keys || !driver->advance_frame)
        return S29_ACTION_REJECTED;
    if (session->invalidated || session->in_progress || !session->epoch ||
        epoch != session->epoch) {
        session->invalidated = true;
        return S29_ACTION_UNCERTAIN;
    }
    if (!action_id || action_id <= session->last_action_id || !key || key > 128 ||
        (key & (key - 1)) || !press_frames || press_frames > 60 ||
        !budget_ms || budget_ms > 5000)
        return S29_ACTION_REJECTED;

    session->in_progress = true;
    session->last_action_id = action_id;
    uint64_t start = driver->clock_ms(driver->context);
    uint64_t previous_time = start;
    if (!still_current(driver, epoch, start, budget_ms, &previous_time)) goto uncertain;
    uint64_t frame = driver->frame_count(driver->context);
    if (!still_current(driver, epoch, start, budget_ms, &previous_time)) goto uncertain;
    if (session->has_last_settled_frame && frame != session->last_settled_frame) goto uncertain;
    uint64_t required_frames = (uint64_t) press_frames + 1;
    if (driver->maximum_frame < required_frames ||
        frame > driver->maximum_frame - required_frames) goto uncertain;
    if (!driver->set_keys(driver->context, key) ||
        !still_current(driver, epoch, start, budget_ms, &previous_time)) goto uncertain;
    for (unsigned i = 0; i < press_frames; ++i) {
        if (!next_frame(driver, epoch, start, budget_ms, &previous_time, &frame)) goto uncertain;
    }
    if (!driver->set_keys(driver->context, 0) ||
        !still_current(driver, epoch, start, budget_ms, &previous_time)) goto uncertain;
    uint64_t release_frame = frame;
    if (!next_frame(driver, epoch, start, budget_ms, &previous_time, &frame)) goto uncertain;
    result->epoch = epoch;
    result->action_id = action_id;
    result->release_frame = release_frame;
    result->settled_frame = frame;
    session->last_settled_frame = frame;
    session->has_last_settled_frame = true;
    session->in_progress = false;
    return S29_ACTION_SETTLED_UNQUALIFIED;

uncertain:
    session->invalidated = true;
    session->in_progress = false;
    return S29_ACTION_UNCERTAIN;
}

bool s29_format_diagnostic(const struct s29_action_result *result, char *buffer, size_t capacity) {
    if (buffer && capacity) buffer[0] = '\0';
    if (!result || !buffer || !capacity || !result->epoch || !result->action_id ||
        result->release_frame == UINT64_MAX ||
        result->settled_frame != result->release_frame + 1) return false;
    int written = snprintf(buffer, capacity,
        "{\"version\":2,\"status\":\"settled_unqualified\",\"epoch\":%" PRIu64
        ",\"action_id\":%" PRIu64 ",\"release_frame\":%" PRIu64
        ",\"settled_frame\":%" PRIu64 "}",
        result->epoch, result->action_id, result->release_frame, result->settled_frame);
    if (written < 0 || (size_t) written >= capacity) {
        buffer[0] = '\0';
        return false;
    }
    return true;
}

bool s29_format_capture_refusal(const struct s29_action_result *result, char *buffer, size_t capacity) {
    if (buffer && capacity) buffer[0] = '\0';
    if (!result || !buffer || !capacity || !result->epoch || !result->action_id ||
        result->release_frame == UINT64_MAX ||
        result->settled_frame != result->release_frame + 1 ||
        !result->capture_refused_unsupported || result->capture_frame != result->settled_frame)
        return false;
    int written = snprintf(buffer, capacity,
        "{\"version\":3,\"status\":\"settled_unqualified\",\"epoch\":%" PRIu64
        ",\"action_id\":%" PRIu64 ",\"release_frame\":%" PRIu64
        ",\"settled_frame\":%" PRIu64 ",\"capture_status\":\"unsupported\""
        ",\"capture_frame\":%" PRIu64 ",\"read_map_id\":\"%s\"}",
        result->epoch, result->action_id, result->release_frame, result->settled_frame,
        result->capture_frame, S29_DIAGNOSTIC_READ_MAP_ID);
    if (written < 0 || (size_t) written >= capacity) {
        buffer[0] = '\0';
        return false;
    }
    return true;
}
