#define main fixture_probe_entry
#include "capture-probe.c"
#undef main
#include <fcntl.h>
#include <mgba/core/core.h>
#include <mgba/core/config.h>
#include <mgba/gb/core.h>
#include <mgba-util/vfs.h>

struct LoadObserver {
    struct mCore* owner;
    uint64_t generation;
    unsigned callbacks;
    unsigned char ramBeforeLoad;
    bool invalidated;
    bool exhausted;
};

static struct LoadObserver observer;

void S10ProbeSetStateLoadObserver(void (*callback)(struct mCore*));

void S10ProbeBeforeStateLoad(struct mCore* core) {
    if (core != observer.owner) return;
    observer.ramBeforeLoad = (unsigned char)core->busRead8(core, 0xD356);
    ++observer.callbacks;
    observer.invalidated = true;
    if (observer.generation == UINT64_MAX) {
        observer.exhausted = true;
        return;
    }
    ++observer.generation;
}

static bool sampleIsCurrent(const struct Capture* sample) {
    return observer.owner && !observer.invalidated && !observer.exhausted &&
           sample->generation == observer.generation;
}

int main(int argumentCount, char** arguments) {
    if (fixture_probe_entry(argumentCount, arguments)) return 1;
    struct mCore* core = GBCoreCreate();
    if (!core || !core->init(core)) return 2;
    mCoreInitConfig(core, NULL);
    struct VFile* rom = VFileOpen(arguments[1], O_RDONLY);
    if (!rom || !core->loadROM(core, rom)) return 2;
    core->reset(core);
    observer.owner = core;
    observer.generation = 1;
        S10ProbeSetStateLoadObserver(S10ProbeBeforeStateLoad);
    core->busWrite8(core, 0xD356, 0x12);

    struct Source source;
    memset(&source, 0, sizeof(source));
    source.image = core->getMemoryBlock(core, 0, &source.length);
    source.ram[0] = (unsigned char)core->busRead8(core, 0xD356);
    source.generation = observer.generation;
    source.lifecycleSupported = true;
    struct Control control = { 0, 5000, false };
    struct Capture retained;
    require(capture(&source, &control, &retained, NULL) == CAPTURED &&
            matchesHex(retained.digest, arguments[2]) && sampleIsCurrent(&retained),
            "load observer starts with attributable actual-core fixture capture");

    size_t stateSize = core->stateSize(core);
    if (!stateSize || stateSize > IMAGE_SIZE) return 2;
    void* state = malloc(stateSize);
    void* rejected = calloc(1, stateSize);
    if (!state || !rejected || !core->saveState(core, state)) return 2;
    require(observer.callbacks == 0 && observer.generation == 1,
            "saving native state does not advance the load observer");

    bool loaded = core->loadState(core, rejected);
    require(!loaded && observer.callbacks == 1 && observer.generation == 2 &&
            observer.invalidated && !sampleIsCurrent(&retained) &&
            core->busRead8(core, 0xD356) == 0x12,
            "rejected native state load automatically invalidates retained sample");

    core->busWrite8(core, 0xD356, 0xEE);
    loaded = core->loadState(core, state);
    require(loaded && observer.callbacks == 2 && observer.generation == 3 &&
            observer.ramBeforeLoad == 0xEE &&
            core->busRead8(core, 0xD356) == 0x12 &&
            observer.invalidated && !sampleIsCurrent(&retained),
            "native callback precedes RAM restore and generation stays outside state");

    loaded = core->loadState(core, state);
    require(loaded && observer.callbacks == 3 && observer.generation == 4 &&
            !sampleIsCurrent(&retained),
            "repeated restore cannot revive the original retained generation");

    observer.generation = UINT64_MAX;
    loaded = core->loadState(core, state);
    require(loaded && observer.callbacks == 4 && observer.exhausted &&
            observer.generation == UINT64_MAX && !sampleIsCurrent(&retained),
            "generation exhaustion fails closed instead of wrapping");

    free(rejected);
    free(state);
        S10ProbeSetStateLoadObserver(NULL);
    observer.owner = NULL;
    mCoreConfigDeinit(&core->config);
    core->deinit(core);
    printf("PASS: six native load-observer checks plus eleven CNG fixtures\n");
    printf("LIMIT: test-owned single-core sidecar; loadState entry only; no reset, rewind, frontend, threads, Lua or progress eligibility\n");
    return 0;
}