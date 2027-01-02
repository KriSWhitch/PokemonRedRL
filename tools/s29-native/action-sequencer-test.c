#include "action-sequencer.h"

#ifdef NDEBUG
#undef NDEBUG
#endif
#include <assert.h>
#include <string.h>

struct fixture {
    uint64_t now;
    uint64_t frame;
    uint64_t epoch;
    unsigned keys;
    unsigned run_count;
    unsigned change_epoch_at;
    unsigned milliseconds_per_frame;
    bool stall;
    bool reject_advance;
    char events[80];
    unsigned event_count;
};

static bool current(void *opaque, uint64_t epoch) {
    return ((struct fixture *) opaque)->epoch == epoch;
}

static uint64_t clock_ms(void *opaque) {
    return ((struct fixture *) opaque)->now;
}

static uint64_t frame_count(void *opaque) {
    return ((struct fixture *) opaque)->frame;
}

static bool set_keys(void *opaque, unsigned keys) {
    struct fixture *f = opaque;
    f->keys = keys;
    f->events[f->event_count++] = keys ? 'P' : 'R';
    return true;
}

static bool advance(void *opaque) {
    struct fixture *f = opaque;
    f->events[f->event_count++] = 'F';
    ++f->run_count;
    f->now += f->milliseconds_per_frame;
    if (!f->stall) ++f->frame;
    if (f->run_count == f->change_epoch_at) ++f->epoch;
    return !f->reject_advance;
}

static struct s29_driver driver(struct fixture *f) {
    struct s29_driver d = { f, current, clock_ms, frame_count, set_keys, advance, UINT64_MAX };
    return d;
}

int main(void) {
    struct fixture f = { .epoch = 7 };
    struct s29_driver d = driver(&f);
    struct s29_action_session session = { .epoch = 7 };
    struct s29_action_result result;

    assert(s29_execute_action(&session, &d, 7, 1, 1, 2, 5000, &result) == S29_ACTION_SETTLED_UNQUALIFIED);
    assert(!strcmp(f.events, "PFFRF"));
    assert(result.epoch == 7 && result.action_id == 1 && result.release_frame == 2 && result.settled_frame == 3);
    char wire[256];
    assert(s29_format_diagnostic(&result, wire, sizeof(wire)));
    assert(!strcmp(wire, "{\"version\":2,\"status\":\"settled_unqualified\",\"epoch\":7,"
                         "\"action_id\":1,\"release_frame\":2,\"settled_frame\":3}"));
    assert(!s29_format_diagnostic(&result, wire, 8));
    assert(wire[0] == '\0');
    assert(f.keys == 0 && !session.invalidated);
    assert(s29_execute_action(&session, &d, 7, 1, 1, 2, 5000, &result) == S29_ACTION_REJECTED);
    assert(s29_execute_action(&session, &d, 8, 2, 1, 2, 5000, &result) == S29_ACTION_UNCERTAIN);
    assert(session.invalidated);
    assert(s29_execute_action(&session, &d, 7, 2, 1, 2, 5000, &result) == S29_ACTION_UNCERTAIN);

    memset(&f, 0, sizeof(f));
    f.epoch = 7;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_action(&session, &d, 7, 1, 1, 2, 5000, &result) == S29_ACTION_SETTLED_UNQUALIFIED);
    assert(s29_execute_action(&session, &d, 7, 2, 1, 2, 5000, &result) == S29_ACTION_SETTLED_UNQUALIFIED);
    assert(result.release_frame == 5 && result.settled_frame == 6);
    unsigned prior_events = f.event_count;
    ++f.frame;
    assert(s29_execute_action(&session, &d, 7, 3, 1, 1, 5000, &result) == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id && f.event_count == prior_events);

    memset(&f, 0, sizeof(f));
    f.epoch = 7;
    f.frame = UINT64_MAX - 1;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_action(&session, &d, 7, 1, 1, 1, 5000, &result) == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id && f.event_count == 0);

    memset(&f, 0, sizeof(f));
    f.epoch = 7;
    f.frame = UINT32_MAX - 1;
    d.maximum_frame = UINT32_MAX;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_action(&session, &d, 7, 1, 1, 1, 5000, &result) == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id && f.event_count == 0);
    d.maximum_frame = UINT64_MAX;

    memset(&f, 0, sizeof(f));
    f.epoch = 7;
    f.change_epoch_at = 1;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_action(&session, &d, 7, 1, 1, 2, 5000, &result) == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !strcmp(f.events, "PF"));

    memset(&f, 0, sizeof(f));
    f.epoch = 7;
    f.stall = true;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_action(&session, &d, 7, 1, 1, 2, 5000, &result) == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !strcmp(f.events, "PF"));

    memset(&f, 0, sizeof(f));
    f.epoch = 7;
    f.milliseconds_per_frame = 10;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_action(&session, &d, 7, 1, 1, 2, 10, &result) == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id && !strcmp(f.events, "PF"));

    memset(&f, 0, sizeof(f));
    f.epoch = 7;
    f.reject_advance = true;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_action(&session, &d, 7, 1, 1, 2, 5000, &result) == S29_ACTION_UNCERTAIN);
    assert(session.invalidated && !result.action_id && !strcmp(f.events, "PF"));

    memset(&f, 0, sizeof(f));
    f.epoch = 7;
    session = (struct s29_action_session) { .epoch = 7 };
    assert(s29_execute_action(&session, &d, 7, 0, 1, 2, 5000, &result) == S29_ACTION_REJECTED);
    assert(s29_execute_action(&session, &d, 7, 1, 0, 2, 5000, &result) == S29_ACTION_REJECTED);
    assert(s29_execute_action(&session, &d, 7, 1, 1, 0, 5000, &result) == S29_ACTION_REJECTED);
    assert(s29_execute_action(&session, &d, 7, 1, 1, 2, 5001, &result) == S29_ACTION_REJECTED);
    assert(s29_execute_action(&session, &d, 7, 1, 1, 61, 5000, &result) == S29_ACTION_REJECTED);
    assert(f.event_count == 0 && !session.invalidated);

    assert(s29_execute_action(&session, &d, 7, 1, 1, 60, 5000, &result) == S29_ACTION_SETTLED_UNQUALIFIED);
    assert(result.release_frame == 60 && result.settled_frame == 61 && f.event_count == 63);
    return 0;
}
