#define main fixture_probe_entry
#include "capture-probe.c"
#undef main
#include <fcntl.h>
#include <mgba/core/core.h>
#include <mgba/core/config.h>
#include <mgba/core/rewind.h>
#include <mgba/core/serialize.h>
#include <mgba/gb/core.h>
#include <mgba-util/vfs.h>

struct CoreEpoch {
    struct mCore* owner;
    uint64_t attachment;
    uint64_t generation;
    unsigned resets;
    unsigned loads;
    unsigned namedAttempts;
    unsigned namedEnds;
    unsigned namedDepth;
    unsigned char ramBeforeLoad;
    bool lastNamedSuccess;
    bool invalidated;
    bool exhausted;
};

struct ObservedSample {
    struct mCore* owner;
    uint64_t attachment;
    struct Capture capture;
};

static struct CoreEpoch epochs[2];
static uint64_t nextAttachment = 1;

void S10ProbeSetResetObserver(void (*callback)(struct mCore*));
void S10ProbeSetStateLoadObserver(void (*callback)(struct mCore*));
void S10ProbeSetNamedLoadObserver(void (*callback)(struct mCore*, bool, bool));

static struct CoreEpoch* findCore(struct mCore* core) {
    if (!core) return NULL;
    for (size_t index = 0; index < 2; ++index)
        if (epochs[index].owner == core) return &epochs[index];
    return NULL;
}

static struct CoreEpoch* attachCore(struct mCore* core) {
    if (!core || findCore(core) || nextAttachment == UINT64_MAX) return NULL;
    for (size_t index = 0; index < 2; ++index) {
        if (epochs[index].owner) continue;
        memset(&epochs[index], 0, sizeof(epochs[index]));
        epochs[index].owner = core;
        epochs[index].attachment = nextAttachment++;
        epochs[index].generation = 1;
        return &epochs[index];
    }
    return NULL;
}

static void detachCore(struct mCore* core) {
    struct CoreEpoch* epoch = findCore(core);
    if (epoch) memset(epoch, 0, sizeof(*epoch));
}

static void invalidate(struct CoreEpoch* epoch) {
    epoch->invalidated = true;
    if (epoch->generation == UINT64_MAX) epoch->exhausted = true;
    else ++epoch->generation;
}

static void beforeReset(struct mCore* core) {
    struct CoreEpoch* epoch = findCore(core);
    if (!epoch) return;
    ++epoch->resets;
    invalidate(epoch);
}

void beforeLoad(struct mCore* core) {
    struct CoreEpoch* epoch = findCore(core);
    if (!epoch) return;
    epoch->ramBeforeLoad = (unsigned char)core->busRead8(core, 0xD356);
    ++epoch->loads;
    if (!epoch->namedDepth) invalidate(epoch);
}

void beforeNamedLoad(struct mCore* core, bool entering, bool success) {
    struct CoreEpoch* epoch = findCore(core);
    if (!epoch) return;
    if (entering) {
        ++epoch->namedAttempts;
        ++epoch->namedDepth;
        invalidate(epoch);
    } else {
        if (!epoch->namedDepth || !epoch->invalidated)
            require(false, "named observer exit is paired and remains invalidated");
        --epoch->namedDepth;
        ++epoch->namedEnds;
        epoch->lastNamedSuccess = success;
    }
}

static bool matchesEpoch(const struct ObservedSample* sample) {
    struct CoreEpoch* epoch = findCore(sample->owner);
    return epoch && epoch->attachment == sample->attachment &&
           epoch->generation == sample->capture.generation &&
           !epoch->invalidated && !epoch->exhausted && !epoch->namedDepth;
}

static bool (*nativeSavedataRestore)(struct mCore*, const void*, size_t, bool);
static struct ObservedSample* observedSavedataSample;
static bool savedataSawActiveInvalidation;
static unsigned char sramBeforeRestore;
static unsigned char sramAfterRestore;

static unsigned char firstSavedataByte(struct mCore* core) {
    void* data = NULL;
    size_t size = core->savedataClone(core, &data);
    if (!size || !data) require(false, "actual SRAM clone is available");
    unsigned char result = ((unsigned char*)data)[0];
    free(data);
    return result;
}

static bool observeSavedataRestore(struct mCore* core, const void* data,
                                   size_t size, bool writeback) {
    struct CoreEpoch* epoch = findCore(core);
    savedataSawActiveInvalidation = epoch && epoch->namedDepth == 1 &&
                                   !matchesEpoch(observedSavedataSample);
    sramBeforeRestore = firstSavedataByte(core);
    bool restored = nativeSavedataRestore(core, data, size, writeback);
    sramAfterRestore = firstSavedataByte(core);
    return restored;
}

static bool captureFixture(struct mCore* core, struct ObservedSample* result,
                           const char* expectedHash) {
    struct CoreEpoch* epoch = findCore(core);
    if (!epoch) return false;
    struct Source source;
    memset(&source, 0, sizeof(source));
    source.image = core->getMemoryBlock(core, 0, &source.length);
    source.ram[0] = (unsigned char)core->busRead8(core, 0xD356);
    source.generation = epoch->generation;
    source.lifecycleSupported = true;
    struct Control control = { 0, 5000, false };
    result->owner = core;
    result->attachment = epoch->attachment;
    return capture(&source, &control, &result->capture, NULL) == CAPTURED &&
           matchesHex(result->capture.digest, expectedHash);
}

static struct mCore* createCore(const char* path) {
    struct mCore* core = GBCoreCreate();
    if (!core || !core->init(core)) return NULL;
    mCoreInitConfig(core, NULL);
    struct VFile* rom = VFileOpen(path, O_RDONLY);
    if (!rom || !core->loadROM(core, rom)) return NULL;
    core->reset(core);
    return core;
}

int main(int argumentCount, char** arguments) {
    if (fixture_probe_entry(argumentCount, arguments)) return 1;
    struct mCore* coreA = createCore(arguments[1]);
    struct mCore* coreB = createCore(arguments[1]);
    if (!coreA || !coreB) return 2;
    struct CoreEpoch* epochA = attachCore(coreA);
    struct CoreEpoch* epochB = attachCore(coreB);
    if (!epochA || !epochB) return 2;
    S10ProbeSetResetObserver(beforeReset);
    S10ProbeSetStateLoadObserver(beforeLoad);
    coreA->busWrite8(coreA, 0xD356, 0x12);
    coreB->busWrite8(coreB, 0xD356, 0x56);
    struct ObservedSample sampleA, sampleB;
    require(captureFixture(coreA, &sampleA, arguments[2]) &&
            captureFixture(coreB, &sampleB, arguments[2]) &&
            matchesEpoch(&sampleA) && matchesEpoch(&sampleB) &&
            sampleA.attachment != sampleB.attachment && !attachCore(coreA),
            "two actual cores have distinct attachment identities and fixture captures");

    size_t stateSize = coreA->stateSize(coreA);
    if (!stateSize || stateSize > IMAGE_SIZE) return 2;
    void* state = malloc(stateSize);
    if (!state || !coreA->saveState(coreA, state)) return 2;
    coreA->reset(coreA);
    require(epochA->generation == 2 && epochA->resets == 1 &&
            !matchesEpoch(&sampleA) && epochB->generation == 1 && matchesEpoch(&sampleB),
            "native reset advances only its owning core epoch");

    bool loaded = coreA->loadState(coreA, state);
    require(loaded && epochA->generation == 3 && epochA->loads == 1 &&
            epochA->resets == 1 && coreA->busRead8(coreA, 0xD356) == 0x12 &&
            epochB->generation == 1 && matchesEpoch(&sampleB),
            "native reset and load share one per-core generation sequence");

    struct mCoreRewindContext rewindA = { 0 };
    mCoreRewindContextInit(&rewindA, 4, false);
    mCoreRewindAppend(&rewindA, coreA);
    coreA->busWrite8(coreA, 0xD356, 0x34);
    mCoreRewindAppend(&rewindA, coreA);
    bool rewound = mCoreRewindRestore(&rewindA, coreA, 1);
    require(rewound && epochA->generation == 4 && epochA->loads == 2 &&
            epochA->ramBeforeLoad == 0x34 &&
            coreA->busRead8(coreA, 0xD356) == 0x12 &&
            epochB->generation == 1 && matchesEpoch(&sampleB),
            "actual rewind reaches native load observer and restores previous RAM");

    rewound = mCoreRewindRestore(&rewindA, coreA, 1);
    require(!rewound && epochA->generation == 4 && epochA->loads == 2,
            "empty rewind history does not invent a native load epoch");

    struct mCoreRewindContext rewindB = { 0 };
    mCoreRewindContextInit(&rewindB, 4, false);
    mCoreRewindAppend(&rewindB, coreB);
    coreB->busWrite8(coreB, 0xD356, 0x78);
    mCoreRewindAppend(&rewindB, coreB);
    const unsigned char invalidVersion[4] = { 0, 0, 0, 0 };
    if (rewindB.previousState->seek(rewindB.previousState, 0, SEEK_SET) != 0 ||
        rewindB.previousState->write(rewindB.previousState, invalidVersion, 4) != 4)
        return 2;
    rewound = mCoreRewindRestore(&rewindB, coreB, 1);
    require(rewound && epochB->generation == 2 && epochB->loads == 1 &&
            coreB->busRead8(coreB, 0xD356) == 0x78 && !matchesEpoch(&sampleB),
            "rewind true cannot reauthorize sample after rejected native State load");
    rewindB.currentState->seek(rewindB.currentState, 0, SEEK_SET);
    loaded = mCoreLoadStateNamed(coreB, rewindB.currentState,
                                SAVESTATE_SAVEDATA | SAVESTATE_RTC);
    require(!loaded && epochB->generation == 3 && epochB->loads == 2 &&
            coreB->busRead8(coreB, 0xD356) == 0x78,
            "same rewind buffer is rejected by named loader despite rewind true");

    uint64_t previousAttachment = epochA->attachment;
    detachCore(coreA);
    epochA = attachCore(coreA);
    require(epochA && epochA->attachment != previousAttachment &&
            epochA->generation == 1 && !matchesEpoch(&sampleA) &&
            epochB->generation == 3,
            "same-pointer reattachment cannot revive an old attachment sample");

            struct ObservedSample boundarySample;
            if (!captureFixture(coreA, &boundarySample, arguments[2]) ||
                !matchesEpoch(&boundarySample)) return 2;
            S10ProbeSetNamedLoadObserver(beforeNamedLoad);
            struct VFile* truncatedState = VFileMemChunk(NULL, 0);
            if (!truncatedState) return 2;
            loaded = mCoreLoadStateNamed(coreA, truncatedState, SAVESTATE_SAVEDATA);
            truncatedState->close(truncatedState);
            require(!loaded && epochA->generation == 2 && epochA->loads == 0 &&
                epochA->namedAttempts == 1 && epochA->namedEnds == 1 &&
                !epochA->namedDepth && !epochA->lastNamedSuccess &&
                !matchesEpoch(&boundarySample) &&
                epochB->generation == 3,
                "early extraction rejection invalidates before native load is reached");

            void* sram = NULL;
            size_t sramSize = coreA->savedataClone(coreA, &sram);
            if (!sram || !sramSize || sramSize > 0x20000) return 2;
            ((unsigned char*)sram)[0] = 0x42;
            if (!coreA->savedataRestore(coreA, sram, sramSize, true)) return 2;
            struct VFile* partialState = VFileMemChunk(NULL, 0);
            if (!partialState || !mCoreSaveStateNamed(coreA, partialState, SAVESTATE_SAVEDATA))
            return 2;
            ((unsigned char*)sram)[0] = 0x99;
            if (!coreA->savedataRestore(coreA, sram, sramSize, true)) return 2;
            free(sram);
            if (partialState->seek(partialState, 0, SEEK_SET) != 0 ||
            partialState->write(partialState, invalidVersion, 4) != 4) return 2;
            epochA->invalidated = false;
            if (!captureFixture(coreA, &boundarySample, arguments[2])) return 2;
            nativeSavedataRestore = coreA->savedataRestore;
            observedSavedataSample = &boundarySample;
            coreA->savedataRestore = observeSavedataRestore;
            loaded = mCoreLoadStateNamed(coreA, partialState, SAVESTATE_SAVEDATA);
            coreA->savedataRestore = nativeSavedataRestore;
            require(!loaded && epochA->generation == 3 && epochA->loads == 1 &&
                epochA->namedAttempts == 2 && epochA->namedEnds == 2 &&
                !epochA->namedDepth && !epochA->lastNamedSuccess &&
                savedataSawActiveInvalidation &&
                sramBeforeRestore == 0x99 && sramAfterRestore == 0x42 &&
                firstSavedataByte(coreA) == 0x42 && !matchesEpoch(&boundarySample) &&
                epochB->generation == 3,
                "rejected native State still restores actual SRAM while named operation is invalid");

            if (partialState->seek(partialState, 0, SEEK_SET) != 0 ||
            partialState->write(partialState, state, 4) != 4) return 2;
            coreA->busWrite8(coreA, 0xD356, 0x7A);
            loaded = mCoreLoadStateNamed(coreA, partialState, SAVESTATE_SAVEDATA);
            require(loaded && epochA->generation == 4 && epochA->loads == 2 &&
                epochA->namedAttempts == 3 && epochA->namedEnds == 3 &&
                !epochA->namedDepth && epochA->lastNamedSuccess && epochA->invalidated &&
                epochA->ramBeforeLoad == 0x7A && coreA->busRead8(coreA, 0xD356) == 0x12 &&
                epochB->generation == 3,
                "successful named load completes once without reauthorizing old captures");
            partialState->close(partialState);

                struct mCoreRewindContext namedRewind = { 0 };
                mCoreRewindContextInit(&namedRewind, 4, false);
                mCoreRewindAppend(&namedRewind, coreA);
                coreA->busWrite8(coreA, 0xD356, 0x7B);
                mCoreRewindAppend(&namedRewind, coreA);
                rewound = mCoreRewindRestore(&namedRewind, coreA, 1);
                require(rewound && epochA->generation == 5 && epochA->loads == 3 &&
                    epochA->namedAttempts == 4 && epochA->namedEnds == 4 &&
                    !epochA->namedDepth && epochA->lastNamedSuccess && epochA->invalidated &&
                    epochA->ramBeforeLoad == 0x7B && coreA->busRead8(coreA, 0xD356) == 0x12 &&
                    epochB->generation == 3,
                    "actual rewind with named hook advances once across nested native load");
                mCoreRewindContextDeinit(&namedRewind);

    epochA->generation = UINT64_MAX;
    coreA->reset(coreA);
    require(epochA->generation == UINT64_MAX && epochA->exhausted &&
            epochA->invalidated && epochB->generation == 3,
            "generation exhaustion is sticky and isolated to the owning core");

    detachCore(coreB);
    coreB->reset(coreB);
    require(!findCore(coreB) && !matchesEpoch(&sampleB) &&
            epochA->generation == UINT64_MAX,
            "unbound core is not automatically attached or granted sample validity");

    mCoreRewindContextDeinit(&rewindB);
    mCoreRewindContextDeinit(&rewindA);
    free(state);
    S10ProbeSetResetObserver(NULL);
    S10ProbeSetStateLoadObserver(NULL);
    S10ProbeSetNamedLoadObserver(NULL);
    detachCore(coreA);
    mCoreConfigDeinit(&coreB->config);
    coreB->deinit(coreB);
    mCoreConfigDeinit(&coreA->config);
    coreA->deinit(coreA);
    printf("PASS: fourteen per-core, rewind and named-load boundary checks plus eleven CNG fixtures\n");
    printf("LIMIT: two-slot non-threaded test registry, fixture support/clock/writes, no production eligibility or guest lifecycle\n");
    return 0;
}