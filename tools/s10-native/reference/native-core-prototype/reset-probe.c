#define main fixture_probe_entry
#include "capture-probe.c"
#undef main
#include <fcntl.h>
#include <mgba/core/core.h>
#include <mgba/core/config.h>
#include <mgba/gb/core.h>
#include <mgba/internal/sm83/sm83.h>
#include <mgba-util/vfs.h>

struct ResetObserver {
    struct mCore* owner;
    uint64_t generation;
    unsigned callbacks;
    uint16_t pcBeforeReset;
    bool invalidated;
    bool exhausted;
};

static struct ResetObserver observer;

void S10ProbeSetResetObserver(void (*callback)(struct mCore*));

static void beforeReset(struct mCore* core) {
    if (core != observer.owner) return;
    struct SM83Core* cpu = core->cpu;
    observer.pcBeforeReset = cpu->pc;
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
    struct SM83Core* cpu = core->cpu;
    observer.owner = core;
    observer.generation = 1;
    S10ProbeSetResetObserver(beforeReset);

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
            "reset observer starts with attributable actual-core fixture capture");

    size_t stateSize = core->stateSize(core);
    if (!stateSize || stateSize > IMAGE_SIZE) return 2;
    void* state = malloc(stateSize);
    if (!state || !core->saveState(core, state)) return 2;
    uint16_t savedPc = cpu->pc;
    cpu->pc = 0x4567;
    core->reset(core);
    require(observer.callbacks == 1 && observer.generation == 2 &&
            observer.pcBeforeReset == 0x4567 && cpu->pc != 0x4567 &&
            observer.invalidated && !sampleIsCurrent(&retained),
            "native reset invalidates retained sample before CPU reset");

    bool loaded = core->loadState(core, state);
    require(loaded && cpu->pc == savedPc && observer.callbacks == 1 &&
            observer.generation == 2 && !sampleIsCurrent(&retained),
            "saved-state restore does not restore the external reset generation");

    cpu->pc = 0x6789;
    core->reset(core);
    require(observer.callbacks == 2 && observer.generation == 3 &&
            observer.pcBeforeReset == 0x6789 && !sampleIsCurrent(&retained),
            "repeated native reset advances generation without reviving sample");

    observer.generation = UINT64_MAX;
    core->reset(core);
    require(observer.callbacks == 3 && observer.exhausted &&
            observer.generation == UINT64_MAX && !sampleIsCurrent(&retained),
            "native reset generation exhaustion is sticky and cannot wrap");

    S10ProbeSetResetObserver(NULL);
    core->reset(core);
    require(observer.callbacks == 3 && observer.generation == UINT64_MAX,
            "detached reset observer is not called during the next reset");

    free(state);
    observer.owner = NULL;
    mCoreConfigDeinit(&core->config);
    core->deinit(core);
    printf("PASS: six native reset-observer checks plus eleven CNG fixtures\n");
    printf("LIMIT: reset-only test sidecar, no unified lifecycle, rewind, guest paths, frontend, threads, Lua or eligible progress\n");
    return 0;
}