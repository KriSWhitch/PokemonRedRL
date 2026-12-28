#define S10_LIFETIME_LIBRARY
#include "lifetime-probe.c"
#include <mgba/core/cheats.h>
#include <mgba/core/rewind.h>
#include <mgba/core/serialize.h>
#include <mgba/core/thread.h>
#include <mgba/internal/gb/gb.h>
#include <mgba/internal/gb/memory.h>
#include <mgba/internal/sm83/sm83.h>

void S10ProbeSetResetObserver(void (*callback)(struct mCore*));
void S10ProbeSetStateLoadObserver(void (*callback)(struct mCore*));
void S10ProbeSetNamedLoadObserver(void (*callback)(struct mCore*, bool, bool));

static const struct ImageSample* writeWitness;
static bool writeInvalidatedAtEntry;
static unsigned char romBeforeWrite;
static uint32_t wordBeforeWrite;
static unsigned writeNotifications;
static unsigned aliasNotifications;
static const struct ImageSample* aliasWitness;
static bool aliasInvalidatedAtEntry;
static unsigned romAliasNotifications;
static const struct ImageSample* romAliasWitness;
static bool romAliasInvalidatedAtEntry;
static unsigned memoryAliasNotifications;
static size_t lastMemoryAliasId;
static const struct ImageSample* memoryAliasWitness;
static bool memoryAliasInvalidatedAtEntry;
static unsigned executionBegins;
static unsigned executionEnds;
static unsigned cpuExecutionBegins;
static unsigned cpuExecutionEnds;
static bool cpuEntryBlocked;
static bool cpuExitBlocked;
static bool nestCpuIRQ;
static bool traceCpuIRQ;
struct ThreadPublicationProbe {
        const char* romPath;
        const char* romHash;
        struct mCore* owner;
        const struct ImageSample* prior;
        struct ImageSample published;
        bool ranOnOwnerThread;
        bool priorInvalidated;
        bool loaded;
        bool captured;
        bool sampleCurrent;
};
static bool irqAtEntry;
static bool irqAtExit;
static const struct ImageSample* executionWitness;
static bool executionEntryBlocked;
static bool executionExitBlocked;
static unsigned char executionExitRam;
static const char* referenceHash;
static bool nestExecution;
static const char* registerTarget;
static int32_t registerAtEntry;
static int32_t registerAtExit;
static struct mCore* resetCore;
static void (*nativeBoardReset)(struct SM83Core*);
static unsigned boardResetCalls;
static bool boardEntryBlocked;
static bool boardExitBlocked;
static void (*nativeActiveRegion)(struct SM83Core*, uint16_t);
static unsigned boardRegionCalls;
static bool boardRegionBlocked;

static bool resetCaptureRefused(void) {
        struct ImageSample blocked = { 0 };
        blocked.ownerKey = 42;
        unsigned char before[sizeof(blocked)];
        memcpy(before, &blocked, sizeof(blocked));
        struct Lifetime* lifetime = findLifetime((uintptr_t)resetCore);
        return lifetime && lifetime->executionDepth && !sameImageLifetime(executionWitness) &&
                !captureImage(resetCore, &blocked, referenceHash) && !memcmp(before, &blocked, sizeof(blocked));
}

static void observeBoardReset(struct SM83Core* cpu) {
        ++boardResetCalls;
        bool before = resetCaptureRefused();
        boardEntryBlocked = boardEntryBlocked && before;
        nativeBoardReset(cpu);
        bool after = resetCaptureRefused();
        boardExitBlocked = boardExitBlocked && after;
}

static void observeResetActiveRegion(struct SM83Core* cpu, uint16_t address) {
        ++boardRegionCalls;
        bool before = resetCaptureRefused();
        nativeActiveRegion(cpu, address);
        bool after = resetCaptureRefused();
        boardRegionBlocked = boardRegionBlocked && before && after;
}

static void observeExecution(struct mCore* core, bool entering, bool cpuCall) {
        struct Lifetime* lifetime = findLifetime((uintptr_t)core);
        if (!lifetime) return;
        if (entering) {
                if (cpuCall) ++cpuExecutionBegins;
                else ++executionBegins;
                if (!lifetime->executionDepth) advanceSampleEpoch(lifetime);
                ++lifetime->executionDepth;
                if (cpuCall && traceCpuIRQ) irqAtEntry = ((struct SM83Core*)core->cpu)->irqPending;
                if (!cpuCall && nestExecution && lifetime->executionDepth == 1) core->step(core);
                if (cpuCall && nestCpuIRQ && lifetime->executionDepth == 1) SM83RaiseIRQ(core->cpu);
        } else {
                if (cpuCall) ++cpuExecutionEnds;
                else ++executionEnds;
                if (!lifetime->executionDepth) require(false, "execution exit has matching entry");
                if (cpuCall && traceCpuIRQ) irqAtExit = ((struct SM83Core*)core->cpu)->irqPending;
        }
        struct ImageSample blocked = { 0 };
        unsigned char before[sizeof(blocked)];
        memcpy(before, &blocked, sizeof(blocked));
        bool refused = (!executionWitness || !sameImageLifetime(executionWitness)) &&
                !captureImage(core, &blocked, referenceHash) && !memcmp(before, &blocked, sizeof(blocked));
        if (cpuCall) {
                if (entering) cpuEntryBlocked = cpuEntryBlocked && refused;
                else cpuExitBlocked = cpuExitBlocked && refused;
        }
        if (registerTarget) {
                int32_t observed;
                if (!core->readRegister(core, registerTarget, &observed)) return;
                if (entering) registerAtEntry = observed;
                else registerAtExit = observed;
        }
        if (entering) executionEntryBlocked = refused;
        else {
                executionExitBlocked = refused;
                executionExitRam = (unsigned char)core->busRead8(core, 0xD356);
                --lifetime->executionDepth;
        }
}

void observeUnifiedExecution(struct mCore* core, bool entering) {
        observeExecution(core, entering, false);
}

void observeUnifiedCpuExecution(struct SM83Core* cpu, bool entering) {
        for (size_t index = 0; index < sizeof(lifetimes) / sizeof(lifetimes[0]); ++index) {
                if (lifetimes[index].owner && lifetimes[index].owner->cpu == cpu) {
                        observeExecution(lifetimes[index].owner, entering, true);
                        return;
                }
        }
}

static void captureOnOwnerThread(struct mCoreThread* context) {
        struct ThreadPublicationProbe* probe = context->userData;
        probe->ranOnOwnerThread = mCoreThreadGet() == context && context->core == probe->owner;
        probe->priorInvalidated = !sameImageLifetime(probe->prior);
        probe->loaded = loadReference(context->core, probe->romPath);
        probe->captured = probe->loaded &&
                captureImage(context->core, &probe->published, probe->romHash);
        probe->sampleCurrent = probe->captured && sameImageLifetime(&probe->published);
}

struct ProductionEvidenceProbe {
        const char* romHash;
        bool ranOnOwnerThread;
        bool defaultUnsupported;
        bool sampleMatches;
        bool invalidInputsFailClosed;
        bool mutationAdvances;
        bool resetEntryRefused;
        bool resetExitRefused;
        bool resetRecovery;
        unsigned resetEntries;
        unsigned resetExits;
        bool stateLoadRefused;
        bool rejectedStateLoadRefused;
        bool stateLoadRecovery;
};

struct ProductionFailClosedProbe {
        const char* romPath;
        bool defaultUnsupported;
        bool directMutationUnsupported;
        bool resetUnsupported;
        bool nativeStateLoadsUnsupported;
        bool namedStateLoadsUnsupported;
        bool rewindUnsupported;
        bool unloadReloadUnsupported;
        bool yankResetUnsupported;
        bool operationsSucceeded;
};

static bool productionEvidenceUnsupported(struct mCore* core) {
        struct mCoreProgressEvidence sample;
        struct mCoreProgressEvidence empty = { 0 };
        memset(&sample, 0xA5, sizeof(sample));
        const char* reason = NULL;
        enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason);
        return status == mCORE_PROGRESS_EVIDENCE_UNSUPPORTED && reason &&
                strcmp(reason, "lifecycle_unverified") == 0 &&
                memcmp(&sample, &empty, sizeof(empty)) == 0;
}

static void verifyProductionFailClosedLifecycle(struct mCoreThread* context) {
        struct mCore* core = context->core;
        struct GB* gb = core->board;
        struct ProductionFailClosedProbe* probe = context->userData;
        probe->defaultUnsupported = productionEvidenceUnsupported(core);

        struct SM83Core* cpu = core->cpu;
        if (cpu) cpu->a ^= 0x80;
        if (gb && gb->memory.wramBank) gb->memory.wramBank[0x356] ^= 0x80;
        probe->directMutationUnsupported = productionEvidenceUnsupported(core);

        core->reset(core);
        probe->resetUnsupported = productionEvidenceUnsupported(core);

        size_t stateSize = core->stateSize(core);
        void* state = stateSize && stateSize <= IMAGE_SIZE * 4 ? malloc(stateSize) : NULL;
        bool savedState = state && core->saveState(core, state);
        bool loadedState = savedState && core->loadState(core, state);
        bool rejectedState = false;
        if (state && stateSize >= 4) {
                memset(state, 0, 4);
                rejectedState = !core->loadState(core, state);
        }
        probe->nativeStateLoadsUnsupported = productionEvidenceUnsupported(core);
        probe->operationsSucceeded = savedState && loadedState && rejectedState;
        free(state);

        struct VFile* emptyState = VFileMemChunk(NULL, 0);
        bool rejectedNamedState = emptyState && !mCoreLoadStateNamed(core, emptyState, SAVESTATE_SAVEDATA);
        if (emptyState) emptyState->close(emptyState);
        struct VFile* namedState = VFileMemChunk(NULL, 0);
        bool savedNamedState = namedState && mCoreSaveStateNamed(core, namedState, SAVESTATE_SAVEDATA);
        bool loadedNamedState = savedNamedState && namedState->seek(namedState, 0, SEEK_SET) == 0 &&
                mCoreLoadStateNamed(core, namedState, SAVESTATE_SAVEDATA);
        if (namedState) namedState->close(namedState);
        probe->namedStateLoadsUnsupported = rejectedNamedState && loadedNamedState &&
                productionEvidenceUnsupported(core);
        probe->operationsSucceeded = probe->operationsSucceeded && rejectedNamedState && loadedNamedState;

        struct mCoreRewindContext rewind = { 0 };
        mCoreRewindContextInit(&rewind, 4, false);
        mCoreRewindAppend(&rewind, core);
        core->busWrite8(core, 0xD356, (uint8_t)core->busRead8(core, 0xD356) ^ 0x01);
        mCoreRewindAppend(&rewind, core);
        bool rewound = mCoreRewindRestore(&rewind, core, 1);
        mCoreRewindContextDeinit(&rewind);
        probe->rewindUnsupported = rewound && productionEvidenceUnsupported(core);
        probe->operationsSucceeded = probe->operationsSucceeded && rewound;

        if (gb) GBUnloadROM(gb);
        bool unloaded = gb && !gb->memory.rom && !gb->memory.romSize;
        bool reloaded = loadReference(core, probe->romPath);
        core->reset(core);
        probe->unloadReloadUnsupported = unloaded && reloaded && productionEvidenceUnsupported(core);
        probe->operationsSucceeded = probe->operationsSucceeded && unloaded && reloaded;

        if (gb) GBYankROM(gb);
        core->reset(core);
        probe->yankResetUnsupported = gb && gb->memory.romSize == IMAGE_SIZE &&
                productionEvidenceUnsupported(core);
}

static struct ProductionEvidenceProbe* activeProductionResetProbe;
static bool* activeStateLoadResult;

static void observeProductionStateLoad(struct mCore* core) {
        struct mCoreProgressEvidence sample;
        struct mCoreProgressEvidence empty = { 0 };
        memset(&sample, 0xA5, sizeof(sample));
        const char* reason = NULL;
        enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason);
        *activeStateLoadResult = status == mCORE_PROGRESS_EVIDENCE_UNAVAILABLE && reason &&
                strcmp(reason, "capture_busy") == 0 &&
                memcmp(&sample, &empty, sizeof(empty)) == 0;
        printf("OBSERVE: production state-load capture status=%d reason=%s\n",
                status, reason ? reason : "none");
}

static void observeProductionReset(struct mCore* core, bool entering) {
        struct mCoreProgressEvidence sample;
        struct mCoreProgressEvidence empty = { 0 };
        memset(&sample, 0xA5, sizeof(sample));
        const char* reason = NULL;
        enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason);
        bool refused = status == mCORE_PROGRESS_EVIDENCE_UNAVAILABLE && reason &&
                strcmp(reason, "capture_busy") == 0 &&
                memcmp(&sample, &empty, sizeof(empty)) == 0;
        if (entering) {
                activeProductionResetProbe->resetEntryRefused &= refused;
                ++activeProductionResetProbe->resetEntries;
        } else {
                activeProductionResetProbe->resetExitRefused &= refused;
                ++activeProductionResetProbe->resetExits;
        }
        printf("OBSERVE: production reset %s capture status=%d reason=%s\n",
                entering ? "entry" : "exit", status, reason ? reason : "none");
        if (entering && activeProductionResetProbe->resetEntries == 1) core->reset(core);
}

static void captureProductionEvidence(struct mCoreThread* context) {
        struct ProductionEvidenceProbe* probe = context->userData;
        struct mCore* core = context->core;
        printf("OBSERVE: production evidence callback entered\n");
        fflush(stdout);
        const char* readMapId =
                "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1";
        probe->ranOnOwnerThread = mCoreThreadGet() == context;

        struct mCoreProgressEvidence initiallyRejected;
        struct mCoreProgressEvidence emptyInitial = { 0 };
        memset(&initiallyRejected, 0xA5, sizeof(initiallyRejected));
        const char* initialReason = NULL;
        enum mCoreProgressEvidenceStatus initialStatus = core->captureProgressEvidence(
                core, readMapId, 5000, &initiallyRejected, &initialReason);
        probe->defaultUnsupported = initialStatus == mCORE_PROGRESS_EVIDENCE_UNSUPPORTED &&
                initialReason && strcmp(initialReason, "lifecycle_unverified") == 0 &&
                memcmp(&initiallyRejected, &emptyInitial, sizeof(emptyInitial)) == 0;
        printf("OBSERVE: production default capture status=%d reason=%s\n",
                initialStatus, initialReason ? initialReason : "none");
        ((struct GB*)core->board)->progressEvidenceLifecycleVerified = true;

        struct mCoreProgressEvidence first = { 0 };
        const char* reason = NULL;
        enum mCoreProgressEvidenceStatus status =
                core->captureProgressEvidence(core, readMapId, 5000, &first, &reason);
        printf("OBSERVE: production first capture returned status=%d reason=%s\n",
                status, reason ? reason : "none");
        fflush(stdout);
        bool sourceIdPresent = false;
        for (size_t index = 0; index < sizeof(first.sourceId); ++index) {
                sourceIdPresent = sourceIdPresent || first.sourceId[index] != 0;
        }
        uint8_t eventFlags = (uint8_t) core->busRead8(core, 0xD74B);
        probe->sampleMatches = status == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason &&
                sourceIdPresent && first.generation > 0 && first.sequence == 1 &&
                first.romSize == 1048576 && matchesHex(first.romSha256, probe->romHash) &&
                first.badgesMask == core->busRead8(core, 0xD356) &&
                first.hofTeamCount == core->busRead8(core, 0xD5A2) &&
                first.eventGotStarter == ((eventFlags & 0x04) != 0) &&
                first.eventGotPokedex == ((eventFlags & 0x20) != 0) &&
                first.eventBeatChampionRival == ((core->busRead8(core, 0xD867) & 0x02) != 0) &&
                first.postCreditsReturn == ((core->busRead8(core, 0xD734) & 0x01) != 0);

        struct mCoreProgressEvidence rejected = { 0 };
        reason = NULL;
        enum mCoreProgressEvidenceStatus invalidMapStatus =
                core->captureProgressEvidence(core, "unknown-read-map", 5000, &rejected, &reason);
        struct mCoreProgressEvidence empty = { 0 };
        bool invalidMapRejected = invalidMapStatus == mCORE_PROGRESS_EVIDENCE_UNSUPPORTED &&
                reason && strcmp(reason, "unsupported_read_map") == 0 &&
                memcmp(&rejected, &empty, sizeof(empty)) == 0;
        memset(&rejected, 0xA5, sizeof(rejected));
        reason = NULL;
        enum mCoreProgressEvidenceStatus expiredStatus =
                core->captureProgressEvidence(core, readMapId, 0, &rejected, &reason);
        bool expiredRejected = expiredStatus == mCORE_PROGRESS_EVIDENCE_UNAVAILABLE &&
                reason && strcmp(reason, "capture_busy") == 0 &&
                memcmp(&rejected, &empty, sizeof(empty)) == 0;
        probe->invalidInputsFailClosed = invalidMapRejected && expiredRejected;

        if (status == mCORE_PROGRESS_EVIDENCE_AVAILABLE) {
                uint64_t generation = first.generation;
                uint64_t sequence = first.sequence;
                uint8_t nextBadges = first.badgesMask ^ 0x01;
                core->busWrite8(core, 0xD356, nextBadges);
                struct mCoreProgressEvidence second = { 0 };
                reason = NULL;
                status = core->captureProgressEvidence(core, readMapId, 5000, &second, &reason);
                probe->mutationAdvances = status == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason &&
                        second.generation == generation + 1 && second.sequence == sequence + 1 &&
                        second.badgesMask == nextBadges &&
                        matchesHex(second.romSha256, probe->romHash);
        }
        activeProductionResetProbe = probe;
        probe->resetEntryRefused = true;
        probe->resetExitRefused = true;
        S10ProbeSetExecutionObserver(observeProductionReset);
        core->reset(core);
        S10ProbeSetExecutionObserver(NULL);
        activeProductionResetProbe = NULL;
        struct mCoreProgressEvidence afterReset = { 0 };
        reason = NULL;
        status = core->captureProgressEvidence(core, readMapId, 5000, &afterReset, &reason);
        probe->resetRecovery = status == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason &&
                afterReset.sequence == 3 && afterReset.generation == first.generation + 3;
        size_t stateSize = core->stateSize(core);
        void* state = stateSize && stateSize <= IMAGE_SIZE ? malloc(stateSize) : NULL;
        if (state && core->saveState(core, state)) {
                activeStateLoadResult = &probe->stateLoadRefused;
                S10ProbeSetStateLoadObserver(observeProductionStateLoad);
                bool loaded = core->loadState(core, state);
                activeStateLoadResult = &probe->rejectedStateLoadRefused;
                memset(state, 0, 4);
                bool rejected = !core->loadState(core, state);
                S10ProbeSetStateLoadObserver(NULL);
                activeStateLoadResult = NULL;
                struct mCoreProgressEvidence afterLoad = { 0 };
                reason = NULL;
                status = core->captureProgressEvidence(core, readMapId, 5000, &afterLoad, &reason);
                probe->stateLoadRecovery = loaded && rejected &&
                        status == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason &&
                        afterLoad.sequence == 4 && afterLoad.generation == afterReset.generation + 2;
        }
        free(state);
        printf("OBSERVE: production evidence callback finished\n");
        fflush(stdout);
}

struct GenerationExhaustionProbe {
        bool initialCapture;
        bool reasonPreserved;
};

static void captureGenerationExhaustion(struct mCoreThread* context) {
        struct mCore* core = context->core;
        ((struct GB*)core->board)->progressEvidenceLifecycleVerified = true;
        struct GenerationExhaustionProbe* probe = context->userData;
        const char* readMapId =
                "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1";
        struct mCoreProgressEvidence sample = { 0 };
        const char* reason = NULL;
        enum mCoreProgressEvidenceStatus status =
                core->captureProgressEvidence(core, readMapId, 5000, &sample, &reason);
        probe->initialCapture = status == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason;
        if (!probe->initialCapture || !core->invalidateProgressEvidence) return;

        struct GB* gb = core->board;
        gb->progressEvidenceGeneration = UINT64_MAX;
        core->invalidateProgressEvidence(core);
        struct mCoreProgressEvidence exhausted = { 0 };
        reason = NULL;
        status = core->captureProgressEvidence(core, readMapId, 5000, &exhausted, &reason);
        struct mCoreProgressEvidence empty = { 0 };
        probe->reasonPreserved = status == mCORE_PROGRESS_EVIDENCE_UNSUPPORTED && reason &&
                strcmp(reason, "generation_exhausted") == 0 &&
                memcmp(&exhausted, &empty, sizeof(empty)) == 0;
}

struct NamedEvidenceProbe {
        bool initialCapture;
        bool entryRefused;
        bool exitRefused;
        bool rejected;
        bool remainsUnsupported;
        bool resetDoesNotReauthorize;
        bool successfulLoad;
        bool successfulLoadUnsupported;
};

static struct NamedEvidenceProbe* activeNamedEvidenceProbe;

static bool namedEvidenceUnsupported(struct mCore* core) {
        struct mCoreProgressEvidence sample;
        struct mCoreProgressEvidence empty = { 0 };
        memset(&sample, 0xA5, sizeof(sample));
        const char* reason = NULL;
        enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason);
        printf("OBSERVE: production named-load capture status=%d reason=%s\n",
                status, reason ? reason : "none");
        return status == mCORE_PROGRESS_EVIDENCE_UNSUPPORTED && reason &&
                strcmp(reason, "lifecycle_unverified") == 0 &&
                memcmp(&sample, &empty, sizeof(empty)) == 0;
}

static void observeProductionNamedLoad(struct mCore* core, bool entering, bool success) {
        (void)success;
        if (entering) activeNamedEvidenceProbe->entryRefused = namedEvidenceUnsupported(core);
        else activeNamedEvidenceProbe->exitRefused = namedEvidenceUnsupported(core);
}

static void captureNamedLoadEvidence(struct mCoreThread* context) {
        struct mCore* core = context->core;
        ((struct GB*)core->board)->progressEvidenceLifecycleVerified = true;
        struct NamedEvidenceProbe* probe = context->userData;
        struct mCoreProgressEvidence sample = { 0 };
        const char* reason = NULL;
        probe->initialCapture = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason) == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason;
        struct VFile* empty = VFileMemChunk(NULL, 0);
        if (!empty) return;
        activeNamedEvidenceProbe = probe;
        S10ProbeSetNamedLoadObserver(observeProductionNamedLoad);
        probe->rejected = !mCoreLoadStateNamed(core, empty, SAVESTATE_SAVEDATA);
        S10ProbeSetNamedLoadObserver(NULL);
        activeNamedEvidenceProbe = NULL;
        empty->close(empty);
        probe->remainsUnsupported = namedEvidenceUnsupported(core);
        core->reset(core);
        probe->resetDoesNotReauthorize = namedEvidenceUnsupported(core);
        struct VFile* valid = VFileMemChunk(NULL, 0);
        if (valid) {
                if (mCoreSaveStateNamed(core, valid, SAVESTATE_SAVEDATA)) {
                        probe->successfulLoad = mCoreLoadStateNamed(core, valid, SAVESTATE_SAVEDATA);
                        probe->successfulLoadUnsupported = namedEvidenceUnsupported(core);
                }
                valid->close(valid);
        }
}

struct YankEvidenceProbe {
        bool initialCapture;
        bool yanked;
        bool yankUnsupported;
        bool resetUnsupported;
};

static void captureYankEvidence(struct mCoreThread* context) {
        struct mCore* core = context->core;
        struct GB* gb = core->board;
        struct YankEvidenceProbe* probe = context->userData;
        gb->progressEvidenceLifecycleVerified = true;
        struct mCoreProgressEvidence sample = { 0 };
        const char* reason = NULL;
        probe->initialCapture = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason) == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason;
        GBYankROM(gb);
        probe->yanked = gb->memory.romSize == 0;
        probe->yankUnsupported = namedEvidenceUnsupported(core);
        core->reset(core);
        probe->resetUnsupported = gb->memory.romSize == 1048576 && namedEvidenceUnsupported(core);
}

struct DirectReloadEvidenceProbe {
        const char* romPath;
        bool initialCapture;
        bool unloaded;
        bool reloaded;
        bool remainsUnsupported;
};

struct ContendedCaptureProbe {
        HANDLE acquired;
        HANDLE release;
        HANDLE expired;
        struct GB* gb;
        bool refusedWhileHeld;
        bool recovered;
};

struct ReentrantCaptureProbe {
        uint32_t (*originalRead)(struct mCore*, uint32_t);
        bool invoked;
        bool refused;
        bool ordered;
};

static struct ReentrantCaptureProbe* activeReentrantProbe;

struct NestedMutationProbe {
        uint32_t (*originalRead)(struct mCore*, uint32_t);
        bool invoked;
        bool refused;
        bool recovered;
};

static struct NestedMutationProbe* activeNestedMutationProbe;

static uint32_t nestedMutationBusRead(struct mCore* core, uint32_t address) {
        struct NestedMutationProbe* probe = activeNestedMutationProbe;
        if (!probe->invoked) {
                probe->invoked = true;
                core->busWrite8(core, 0xD356, 0x5A);
        }
        return probe->originalRead(core, address);
}

static void captureDuringNestedMutation(struct mCoreThread* context) {
        struct mCore* core = context->core;
        struct NestedMutationProbe* probe = context->userData;
        struct GB* gb = core->board;
        gb->progressEvidenceLifecycleVerified = true;
        uint64_t initialGeneration = gb->progressEvidenceGeneration;
        probe->originalRead = core->busRead8;
        activeNestedMutationProbe = probe;
        core->busRead8 = nestedMutationBusRead;
        struct mCoreProgressEvidence sample;
        struct mCoreProgressEvidence empty = { 0 };
        memset(&sample, 0xA5, sizeof(sample));
        const char* reason = NULL;
        enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason);
        core->busRead8 = probe->originalRead;
        activeNestedMutationProbe = NULL;
        probe->refused = status == mCORE_PROGRESS_EVIDENCE_UNAVAILABLE &&
                reason && strcmp(reason, "capture_busy") == 0 &&
                memcmp(&sample, &empty, sizeof(empty)) == 0;
        reason = NULL;
        status = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason);
        probe->recovered = status == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason &&
                sample.sequence == 1 && sample.generation == initialGeneration + 1 &&
                sample.badgesMask == 0x5A;
}

static uint32_t reentrantBusRead(struct mCore* core, uint32_t address) {
        struct ReentrantCaptureProbe* probe = activeReentrantProbe;
        if (!probe->invoked) {
                probe->invoked = true;
                struct mCoreProgressEvidence nested;
                struct mCoreProgressEvidence empty = { 0 };
                memset(&nested, 0xA5, sizeof(nested));
                const char* reason = NULL;
                enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                        core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                        5000, &nested, &reason);
                probe->refused = status == mCORE_PROGRESS_EVIDENCE_UNAVAILABLE &&
                        reason && strcmp(reason, "capture_busy") == 0 &&
                        memcmp(&nested, &empty, sizeof(empty)) == 0;
        }
        return probe->originalRead(core, address);
}

static void captureReentrantEvidence(struct mCoreThread* context) {
        struct mCore* core = context->core;
        struct ReentrantCaptureProbe* probe = context->userData;
        struct GB* gb = core->board;
        gb->progressEvidenceLifecycleVerified = true;
        probe->originalRead = core->busRead8;
        activeReentrantProbe = probe;
        core->busRead8 = reentrantBusRead;
        struct mCoreProgressEvidence first;
        const char* reason = NULL;
        enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &first, &reason);
        core->busRead8 = probe->originalRead;
        activeReentrantProbe = NULL;
        struct mCoreProgressEvidence second;
        const char* secondReason = NULL;
        enum mCoreProgressEvidenceStatus secondStatus = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &second, &secondReason);
        probe->ordered = status == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason &&
                first.sequence == 1 && secondStatus == mCORE_PROGRESS_EVIDENCE_AVAILABLE &&
                !secondReason && second.sequence == 2;
}

static DWORD WINAPI holdEvidenceMutex(LPVOID context) {
        struct ContendedCaptureProbe* probe = context;
        MutexLock(&probe->gb->progressEvidenceMutex);
        SetEvent(probe->acquired);
        if (WaitForSingleObject(probe->release, 1000) != WAIT_OBJECT_0) SetEvent(probe->expired);
        MutexUnlock(&probe->gb->progressEvidenceMutex);
        return 0;
}

static void captureContendedEvidence(struct mCoreThread* context) {
        struct mCore* core = context->core;
        struct ContendedCaptureProbe* probe = context->userData;
        probe->gb = core->board;
        probe->gb->progressEvidenceLifecycleVerified = true;
        probe->acquired = CreateEvent(NULL, TRUE, FALSE, NULL);
        probe->release = CreateEvent(NULL, TRUE, FALSE, NULL);
        probe->expired = CreateEvent(NULL, TRUE, FALSE, NULL);
        HANDLE holder = NULL;
        if (probe->acquired && probe->release && probe->expired)
                holder = CreateThread(NULL, 0, holdEvidenceMutex, probe, 0, NULL);
        bool acquired = holder && WaitForSingleObject(probe->acquired, 2000) == WAIT_OBJECT_0;
        if (acquired) {
                struct mCoreProgressEvidence sample;
                struct mCoreProgressEvidence empty = { 0 };
                memset(&sample, 0xA5, sizeof(sample));
                const char* reason = NULL;
                enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                        core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                        20, &sample, &reason);
                probe->refusedWhileHeld = status == mCORE_PROGRESS_EVIDENCE_UNAVAILABLE &&
                        reason && strcmp(reason, "capture_busy") == 0 &&
                        memcmp(&sample, &empty, sizeof(empty)) == 0 &&
                        WaitForSingleObject(probe->expired, 0) == WAIT_TIMEOUT;
        }
        if (probe->release) {
                SetEvent(probe->release);
        }
        if (holder && WaitForSingleObject(holder, 2000) != WAIT_OBJECT_0) {
                fprintf(stderr, "FAIL: evidence mutex holder did not terminate\n");
                exit(1);
        }
        if (acquired) {
                struct mCoreProgressEvidence sample;
                const char* reason = NULL;
                enum mCoreProgressEvidenceStatus status = core->captureProgressEvidence(
                        core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                        5000, &sample, &reason);
                probe->recovered = status == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason &&
                        sample.sequence == 1;
        }
        if (holder) CloseHandle(holder);
        if (probe->acquired) CloseHandle(probe->acquired);
        if (probe->release) CloseHandle(probe->release);
        if (probe->expired) CloseHandle(probe->expired);
}

static void captureDirectReloadEvidence(struct mCoreThread* context) {
        struct mCore* core = context->core;
        struct GB* gb = core->board;
        struct DirectReloadEvidenceProbe* probe = context->userData;
        gb->progressEvidenceLifecycleVerified = true;
        struct mCoreProgressEvidence sample = { 0 };
        const char* reason = NULL;
        probe->initialCapture = core->captureProgressEvidence(
                core, "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                5000, &sample, &reason) == mCORE_PROGRESS_EVIDENCE_AVAILABLE && !reason;
        GBUnloadROM(gb);
        probe->unloaded = !gb->memory.rom && !gb->memory.romSize;
        struct VFile* rom = VFileOpen(probe->romPath, O_RDONLY);
        if (!rom) return;
        probe->reloaded = GBLoadROM(gb, rom);
        if (!probe->reloaded) return;
        core->reset(core);
        probe->remainsUnsupported = namedEvidenceUnsupported(core);
}

void observeUnifiedMemoryAlias(struct mCore* core, size_t id) {
        struct Lifetime* lifetime = findLifetime((uintptr_t)core);
        if (!lifetime) return;
        ++memoryAliasNotifications;
        lastMemoryAliasId = id;
        lifetime->memoryAliasExposed = true;
        advanceSampleEpoch(lifetime);
        memoryAliasInvalidatedAtEntry = memoryAliasWitness && !sameImageLifetime(memoryAliasWitness);
}

void observeUnifiedRomAlias(struct mCore* core) {
        struct Lifetime* lifetime = findLifetime((uintptr_t)core);
        if (!lifetime) return;
        ++romAliasNotifications;
        lifetime->romAliasExposed = true;
        advanceSampleEpoch(lifetime);
        romAliasInvalidatedAtEntry = romAliasWitness && !sameImageLifetime(romAliasWitness);
}

void observeUnifiedWramAlias(struct mCore* core) {
        struct Lifetime* lifetime = findLifetime((uintptr_t)core);
        if (!lifetime) return;
        ++aliasNotifications;
        lifetime->wramAliasExposed = true;
        advanceSampleEpoch(lifetime);
        aliasInvalidatedAtEntry = aliasWitness && !sameImageLifetime(aliasWitness);
}

void observeUnifiedWrite(struct mCore* core) {
        struct Lifetime* lifetime = findLifetime((uintptr_t)core);
        if (!lifetime) return;
        ++writeNotifications;
        if (lifetime->ramInitialized)
                lifetime->ramBeforeMutation = (unsigned char)core->busRead8(core, 0xD356);
        romBeforeWrite = (unsigned char)core->busRead8(core, 0x150);
        wordBeforeWrite = core->busRead32(core, 0xD356);
        advanceSampleEpoch(lifetime);
        writeInvalidatedAtEntry = writeWitness && !sameImageLifetime(writeWitness);
}

void observeUnifiedReset(struct mCore* core) {
    struct Lifetime* lifetime = findLifetime((uintptr_t)core);
    if (!lifetime) return;
        if (lifetime->ramInitialized)
                lifetime->ramBeforeMutation = (unsigned char)core->busRead8(core, 0xD356);
    ++lifetime->resets;
        if (!lifetime->executionDepth) advanceSampleEpoch(lifetime);
}

void observeUnifiedNativeLoad(struct mCore* core) {
    struct Lifetime* lifetime = findLifetime((uintptr_t)core);
    if (!lifetime) return;
    lifetime->ramBeforeMutation = (unsigned char)core->busRead8(core, 0xD356);
    ++lifetime->nativeLoads;
    if (!lifetime->namedDepth) advanceSampleEpoch(lifetime);
}

void observeUnifiedNamedLoad(struct mCore* core, bool entering, bool success) {
    struct Lifetime* lifetime = findLifetime((uintptr_t)core);
    if (!lifetime) return;
    if (entering) {
        ++lifetime->namedBegins;
        ++lifetime->namedDepth;
        advanceSampleEpoch(lifetime);
    } else {
        if (!lifetime->namedDepth) require(false, "unified named exit has matching entry");
        --lifetime->namedDepth;
        ++lifetime->namedEnds;
        lifetime->namedSuccess = success;
    }
}

static unsigned char savedataByte(struct mCore* core) {
    void* data = NULL;
    size_t size = core->savedataClone(core, &data);
    if (!data || !size) require(false, "unified actual savedata clone is available");
    unsigned char value = ((unsigned char*)data)[0];
    free(data);
    return value;
}

static bool (*restoreSavedata)(struct mCore*, const void*, size_t, bool);
static const struct ImageSample* partialWitness;
static bool captureBlockedDuringSavedata;
static unsigned char beforeSavedata, afterSavedata;
static const struct ImageSample* patchWitness;
static unsigned patchBegins, patchEnds;
static bool patchEntryBlocked, patchExitBlocked;
static const struct ImageSample* savedataMutationWitness;
static bool savedataMutationEntryBlocked;

static bool observeUnifiedSavedata(struct mCore* core, const void* data,
                                   size_t size, bool writeback) {
    struct ImageSample attempted = { 0 };
    struct Lifetime* lifetime = findLifetime((uintptr_t)core);
    captureBlockedDuringSavedata = lifetime && lifetime->namedDepth == 1 &&
        !sameImageLifetime(partialWitness) && !captureImage(core, &attempted, referenceHash);
    beforeSavedata = savedataByte(core);
    bool restored = restoreSavedata(core, data, size, writeback);
    afterSavedata = savedataByte(core);
    return restored;
}

static bool patchCaptureBlockedAtBoundary(struct mCore* core) {
        if (!patchWitness || patchWitness->ownerKey != (uintptr_t)core) return false;
        struct ImageSample attempted = { 0 };
        unsigned char before[sizeof(attempted)];
        memcpy(before, &attempted, sizeof(attempted));
        return !sameImageLifetime(patchWitness) &&
                !captureImage(core, &attempted, referenceHash) &&
                !memcmp(before, &attempted, sizeof(attempted));
}

static bool savedataMutationCaptureBlockedAtBoundary(struct mCore* core) {
        if (!savedataMutationWitness || savedataMutationWitness->ownerKey != (uintptr_t)core) return false;
        struct ImageSample attempted = { 0 };
        unsigned char before[sizeof(attempted)];
        memcpy(before, &attempted, sizeof(attempted));
        return !sameImageLifetime(savedataMutationWitness) &&
                !captureImage(core, &attempted, referenceHash) &&
                !memcmp(before, &attempted, sizeof(attempted));
}

static void observeUnifiedLifetime(struct mCore* core, enum S10LifetimeEvent event, bool success) {
        observeLifetime(core, event, success);
        if (event == S10_IMAGE_PATCH_BEGIN) {
                ++patchBegins;
                patchEntryBlocked = patchEntryBlocked && patchCaptureBlockedAtBoundary(core);
        } else if (event == S10_IMAGE_PATCH_END) {
                ++patchEnds;
                patchExitBlocked = patchExitBlocked && patchCaptureBlockedAtBoundary(core);
        } else if (event == S10_SAVEDATA_LOAD_BEGIN ||
                   event == S10_SAVEDATA_RESTORE_BEGIN) {
                savedataMutationEntryBlocked = savedataMutationCaptureBlockedAtBoundary(core);
        }
}

int main(int argumentCount, char** arguments) {
    if (fixture_probe_entry(argumentCount, arguments)) return 1;
    referenceHash = arguments[2];
    S10ProbeSetLifetimeObserver(observeUnifiedLifetime);
    struct mCore* coreA = createInitializedCore();
    struct mCore* coreB = createInitializedCore();
    if (!coreA || !coreB) return 2;
    struct Lifetime* lifetimeA = findLifetime((uintptr_t)coreA);
    struct Lifetime* lifetimeB = findLifetime((uintptr_t)coreB);
    if (!lifetimeA || !lifetimeB) return 2;
    struct ImageSample sampleA, sampleB;
    if (!loadReference(coreA, arguments[1]) || !loadReference(coreB, arguments[1])) return 2;
    coreA->busWrite8(coreA, 0xD356, 0x12);
    coreB->busWrite8(coreB, 0xD356, 0x56);
    require(captureImage(coreA, &sampleA, arguments[2]) &&
            captureImage(coreB, &sampleB, arguments[2]) &&
            lifetimeA->generation == 2 && lifetimeB->generation == 2 &&
            sampleA.capture.ram[0] == 0x12 && sampleB.capture.ram[0] == 0x56 &&
            sampleA.attachment != sampleB.attachment,
            "automatic owner registry captures actual image and RAM for two independent cores");

    S10ProbeSetResetObserver(observeUnifiedReset);
    S10ProbeSetStateLoadObserver(observeUnifiedNativeLoad);
    S10ProbeSetNamedLoadObserver(observeUnifiedNamedLoad);
    coreA->reset(coreA);
    require(lifetimeA->generation == 3 && lifetimeA->resets == 1 &&
            lifetimeA->ramBeforeMutation == 0x12 && !sameImageLifetime(&sampleA) &&
            sameImageLifetime(&sampleB),
            "automatic image registry invalidates retained RAM sample on native reset");

    coreA->busWrite8(coreA, 0xD356, 0x11);
    size_t stateSize = coreA->stateSize(coreA);
    if (!stateSize || stateSize > IMAGE_SIZE) return 2;
    void* state = malloc(stateSize);
    if (!state || !coreA->saveState(coreA, state) ||
        !captureImage(coreA, &sampleA, arguments[2])) return 2;
    unsigned char validVersion[4];
    memcpy(validVersion, state, 4);
    coreA->busWrite8(coreA, 0xD356, 0x22);
    bool loaded = coreA->loadState(coreA, state);
    require(loaded && lifetimeA->generation == 4 && lifetimeA->nativeLoads == 1 &&
            lifetimeA->ramBeforeMutation == 0x22 && coreA->busRead8(coreA, 0xD356) == 0x11 &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "direct native State restore advances the automatic owner's same external epoch");

    memset(state, 0, 4);
    coreA->busWrite8(coreA, 0xD356, 0x44);
    if (!captureImage(coreA, &sampleA, arguments[2])) return 2;
    loaded = coreA->loadState(coreA, state);
    require(!loaded && lifetimeA->generation == 5 && lifetimeA->nativeLoads == 2 &&
            lifetimeA->ramBeforeMutation == 0x44 && coreA->busRead8(coreA, 0xD356) == 0x44 &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "rejected direct State invalidates unified sample despite unchanged image and RAM");

    struct VFile* empty = VFileMemChunk(NULL, 0);
    if (!empty || !captureImage(coreA, &sampleA, arguments[2])) return 2;
    loaded = mCoreLoadStateNamed(coreA, empty, SAVESTATE_SAVEDATA);
    empty->close(empty);
    require(!loaded && lifetimeA->generation == 6 && lifetimeA->nativeLoads == 2 &&
            lifetimeA->namedBegins == 1 && lifetimeA->namedEnds == 1 &&
            !lifetimeA->namedDepth && !lifetimeA->namedSuccess &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "early named extraction rejection shares image owner's epoch without native load");

    void* sram = NULL;
    size_t sramSize = coreA->savedataClone(coreA, &sram);
    if (!sram || !sramSize || sramSize > 0x20000) return 2;
    ((unsigned char*)sram)[0] = 0x42;
    if (!coreA->savedataRestore(coreA, sram, sramSize, true)) return 2;
    struct VFile* partial = VFileMemChunk(NULL, 0);
    if (!partial || !mCoreSaveStateNamed(coreA, partial, SAVESTATE_SAVEDATA)) return 2;
    ((unsigned char*)sram)[0] = 0x99;
    if (!coreA->savedataRestore(coreA, sram, sramSize, true)) return 2;
    free(sram);
    const unsigned char invalidVersion[4] = { 0, 0, 0, 0 };
    if (partial->seek(partial, 0, SEEK_SET) != 0 ||
        partial->write(partial, invalidVersion, 4) != 4 ||
        !captureImage(coreA, &sampleA, arguments[2])) return 2;
    restoreSavedata = coreA->savedataRestore;
    partialWitness = &sampleA;
    coreA->savedataRestore = observeUnifiedSavedata;
    loaded = mCoreLoadStateNamed(coreA, partial, SAVESTATE_SAVEDATA);
    coreA->savedataRestore = restoreSavedata;
    require(!loaded && lifetimeA->generation == 9 && lifetimeA->nativeLoads == 3 &&
            lifetimeA->namedBegins == 2 && lifetimeA->namedEnds == 2 &&
            !lifetimeA->namedDepth && captureBlockedDuringSavedata &&
            beforeSavedata == 0x99 && afterSavedata == 0x42 &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "unified named barrier blocks capture during actual post-rejection SRAM mutation");

    if (partial->seek(partial, 0, SEEK_SET) != 0 ||
        partial->write(partial, validVersion, 4) != 4 ||
        !captureImage(coreA, &sampleA, arguments[2])) return 2;
    coreA->busWrite8(coreA, 0xD356, 0x66);
    loaded = mCoreLoadStateNamed(coreA, partial, SAVESTATE_SAVEDATA);
    require(loaded && lifetimeA->generation == 10 && lifetimeA->nativeLoads == 4 &&
            lifetimeA->namedBegins == 3 && lifetimeA->namedEnds == 3 &&
            lifetimeA->namedSuccess && !lifetimeA->namedDepth &&
            coreA->busRead8(coreA, 0xD356) == 0x44 && !sameImageLifetime(&sampleA) &&
            sameImageLifetime(&sampleB),
            "successful named load advances unified epoch once across its nested native load");
    partial->close(partial);

    struct mCoreRewindContext rewind = { 0 };
    mCoreRewindContextInit(&rewind, 4, false);
    mCoreRewindAppend(&rewind, coreA);
    if (!captureImage(coreA, &sampleA, arguments[2])) return 2;
    coreA->busWrite8(coreA, 0xD356, 0x77);
    mCoreRewindAppend(&rewind, coreA);
    bool rewound = mCoreRewindRestore(&rewind, coreA, 1);
    require(rewound && lifetimeA->generation == 11 && lifetimeA->nativeLoads == 5 &&
            lifetimeA->namedBegins == 4 && lifetimeA->namedEnds == 4 &&
            !lifetimeA->namedDepth && lifetimeA->ramBeforeMutation == 0x77 &&
            coreA->busRead8(coreA, 0xD356) == 0x44 && !sameImageLifetime(&sampleA) &&
            sameImageLifetime(&sampleB),
            "actual rewind uses unified automatic epoch once and rejects retained snapshot");
    mCoreRewindContextDeinit(&rewind);

    if (!captureImage(coreA, &sampleA, arguments[2])) return 2;
    loaded = coreA->loadROM(coreA, NULL);
    require(!loaded && lifetimeA->generation == 12 && !sameImageLifetime(&sampleA) &&
            !captureImage(coreA, &sampleA, arguments[2]) && sameImageLifetime(&sampleB),
            "image load rejection shares reset-load epoch without reviving retained sample");

    if (!loadReference(coreA, arguments[1]) || !captureImage(coreA, &sampleA, arguments[2]))
        return 2;
    require(lifetimeA->generation == 14 && lifetimeA->resets == 2 &&
            sampleA.capture.generation == 14 && sameImageLifetime(&sampleB),
            "actual image reload and native reset advance the same automatically bound epoch");

    struct VFile* failingRom = VFileMemChunk(NULL, IMAGE_SIZE);
    if (!failingRom) return 2;
    failingRom->map = rejectMap;
    loaded = coreA->loadROM(coreA, failingRom);
    require(!loaded && lifetimeA->generation == 15 && !lifetimeA->imageReady &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "destructive replacement failure invalidates unified source after reset and State operations");

    uint64_t oldAttachment = lifetimeA->attachment;
    uintptr_t oldOwner = (uintptr_t)coreA;
    destroyCore(coreA);
    struct mCore* coreC = createInitializedCore();
    if (!coreC) return 2;
    struct Lifetime* lifetimeC = findLifetime((uintptr_t)coreC);
    struct ImageSample sampleC;
    struct VFile* firstRom = VFileOpen(arguments[1], O_RDONLY);
    if (!lifetimeC || !firstRom) return 2;
    loaded = coreC->loadROM(coreC, firstRom);
    require(loaded && lifetimeC->generation == 2 && !lifetimeC->ramInitialized &&
            !captureImage(coreC, &sampleC, arguments[2]) && sameImageLifetime(&sampleB),
            "loaded image before first completed reset cannot emit unavailable RAM as zero sample");
    require(lifetimeC && lifetimeC->attachment != oldAttachment &&
            loadReference(coreC, arguments[1]) && lifetimeC->generation == 4 &&
            captureImage(coreC, &sampleC, arguments[2]) && !sameImageLifetime(&sampleA) &&
            sameImageLifetime(&sampleB),
            "actual core replacement reseeds attachment but cannot revive old unified sample");
    printf("OBSERVE: unified allocator reused old core address: %s\n",
           (uintptr_t)coreC == oldOwner ? "yes" : "no");

    coreC->busWrite8(coreC, 0xD356, 0x12);
    if (!captureImage(coreC, &sampleC, arguments[2])) return 2;
    uint64_t beforeWriteGeneration = lifetimeC->generation;
    struct ImageSample afterWriteSample;
    writeWitness = &sampleC;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    coreC->busWrite8(coreC, 0xD356, 0x34);
    require(captureImage(coreC, &afterWriteSample, arguments[2]) &&
            sampleC.capture.ram[0] == 0x12 && afterWriteSample.capture.ram[0] == 0x34 &&
            lifetimeC->generation == beforeWriteGeneration + 1 && !sameImageLifetime(&sampleC) &&
            writeNotifications == 1 && writeInvalidatedAtEntry &&
            lifetimeC->ramBeforeMutation == 0x12 &&
            sameImageLifetime(&sampleB),
            "direct bus RAM write invalidates retained fixture sample before mutation");

    sampleC = afterWriteSample;
    unsigned char beforePatch = (unsigned char)coreC->busRead8(coreC, 0x150);
    coreC->rawWrite8(coreC, 0x150, 0, beforePatch ^ 0x80);
    require(captureImage(coreC, &afterWriteSample, arguments[3]) &&
            matchesHex(sampleC.capture.digest, arguments[2]) &&
            lifetimeC->generation == beforeWriteGeneration + 2 && !sameImageLifetime(&sampleC) &&
            writeNotifications == 2 && writeInvalidatedAtEntry && romBeforeWrite == beforePatch &&
            sameImageLifetime(&sampleB),
            "direct raw ROM patch invalidates retained fixture image before mutation");

        const struct {
                bool raw;
                bool wide;
                const char* message;
        } wideWrites[] = {
                { false, false, "busWrite16 invalidates once before either byte changes" },
                { false, true, "busWrite32 invalidates once before any of four bytes changes" },
                { true, false, "rawWrite16 invalidates once before either RAM byte changes" },
                { true, true, "rawWrite32 invalidates once before any of four RAM bytes changes" }
        };
        for (size_t caseIndex = 0; caseIndex < sizeof(wideWrites) / sizeof(wideWrites[0]); ++caseIndex) {
                S10ProbeSetWriteObserver(NULL);
                coreC->busWrite32(coreC, 0xD356, 0x11223344);
                if (!captureImage(coreC, &sampleC, arguments[3])) return 2;
                uint64_t generationBeforeWideWrite = lifetimeC->generation;
                unsigned notificationsBeforeWideWrite = writeNotifications;
                S10ProbeSetWriteObserver(observeUnifiedWrite);
                if (wideWrites[caseIndex].raw) {
                        if (wideWrites[caseIndex].wide)
                                coreC->rawWrite32(coreC, 0xD356, 0, 0x55667788);
                        else
                                coreC->rawWrite16(coreC, 0xD356, 0, 0x7788);
                } else {
                        if (wideWrites[caseIndex].wide)
                                coreC->busWrite32(coreC, 0xD356, 0x55667788);
                        else
                                coreC->busWrite16(coreC, 0xD356, 0x7788);
                }
                uint32_t expectedWord = wideWrites[caseIndex].wide ? 0x55667788 : 0x11227788;
                require(wordBeforeWrite == 0x11223344 &&
                                coreC->busRead32(coreC, 0xD356) == expectedWord &&
                                writeNotifications == notificationsBeforeWideWrite + 1 &&
                                lifetimeC->generation == generationBeforeWideWrite + 1 &&
                                writeInvalidatedAtEntry && !sameImageLifetime(&sampleC) &&
                                sampleC.capture.ram[0] == 0x44 &&
                                captureImage(coreC, &afterWriteSample, arguments[3]) &&
                                afterWriteSample.capture.ram[0] == 0x88 && sameImageLifetime(&sampleB),
                                wideWrites[caseIndex].message);
        }

        if (!captureImage(coreC, &sampleC, arguments[3])) return 2;
        size_t romAliasLength = 0;
        unsigned char* ownedRom = malloc(IMAGE_SIZE);
        if (!ownedRom) return 2;
        memset(ownedRom, 0xA5, IMAGE_SIZE);
        bool rejectedCopy = S10ProbeCopyRom(coreC, ownedRom, IMAGE_SIZE - 1) == 0;
        for (size_t byteIndex = 0; byteIndex < IMAGE_SIZE; ++byteIndex)
                rejectedCopy = rejectedCopy && ownedRom[byteIndex] == 0xA5;
        require(rejectedCopy && S10ProbeCopyRom(NULL, ownedRom, IMAGE_SIZE) == 0 &&
                sameImageLifetime(&sampleC) && sameImageLifetime(&sampleB),
                "owned ROM copy refuses wrong capacity without changing destination or fixture attribution");
        struct Source ownedRomSource = { 0 };
        ownedRomSource.image = ownedRom;
        ownedRomSource.length = IMAGE_SIZE;
        ownedRomSource.lifecycleSupported = true;
        struct Control ownedRomControl = { 0, 5000, false };
        struct Capture ownedRomCapture;
        require(S10ProbeCopyRom(coreC, NULL, 0) == IMAGE_SIZE &&
                S10ProbeCopyRom(coreC, ownedRom, IMAGE_SIZE) == IMAGE_SIZE &&
                capture(&ownedRomSource, &ownedRomControl, &ownedRomCapture, NULL) == CAPTURED &&
                matchesHex(ownedRomCapture.digest, arguments[3]) && sameImageLifetime(&sampleC) &&
                sameImageLifetime(&sampleB),
                "owned ROM copy matches actual patched digest without issuing mutable alias");
        if (S10ProbeCopyRom(coreB, ownedRom, IMAGE_SIZE) != IMAGE_SIZE) return 2;
        romAliasWitness = &sampleB;
        S10ProbeSetRomAliasObserver(observeUnifiedRomAlias);
        uint64_t generationBeforeRomAlias = lifetimeB->generation;
        unsigned writesBeforeRomAlias = writeNotifications;
        unsigned char* romAlias = coreB->getMemoryBlock(coreB, GB_REGION_CART_BANK0, &romAliasLength);
        if (!romAlias || romAliasLength != IMAGE_SIZE) return 2;
        struct ImageSample refusedRom = { 0 };
        unsigned char refusedRomBefore[sizeof(refusedRom)];
        memcpy(refusedRomBefore, &refusedRom, sizeof(refusedRom));
        romAlias[0x150] ^= 0x80;
        require(!captureImage(coreB, &refusedRom, arguments[3]) &&
                !memcmp(&refusedRom, refusedRomBefore, sizeof(refusedRom)) &&
                capture(&ownedRomSource, &ownedRomControl, &ownedRomCapture, NULL) == CAPTURED &&
                matchesHex(ownedRomCapture.digest, arguments[2]) &&
                matchesHex(sampleB.capture.digest, arguments[2]) && !sameImageLifetime(&sampleB) &&
                lifetimeB->generation == generationBeforeRomAlias + 1 &&
                lifetimeB->romAliasExposed && romAliasNotifications == 1 && romAliasInvalidatedAtEntry &&
                writeNotifications == writesBeforeRomAlias && sameImageLifetime(&sampleC),
                "ROM alias invalidates before return and refuses fixture sample while owned copy stays immutable");
        romAlias[0x150] ^= 0x80;
        coreB->reset(coreB);
        coreB->unloadROM(coreB);
        bool romReloaded = loadReference(coreB, arguments[1]);
        bool romRefusalSticky = romReloaded && lifetimeB->romAliasExposed &&
                !captureImage(coreB, &refusedRom, arguments[2]) &&
                !memcmp(&refusedRom, refusedRomBefore, sizeof(refusedRom)) &&
                romAliasNotifications == 1 && writeNotifications == writesBeforeRomAlias &&
                !sameImageLifetime(&sampleB) && sameImageLifetime(&sampleC);
        uint64_t exposedAttachment = lifetimeB->attachment;
        destroyCore(coreB);
        coreB = createInitializedCore();
        lifetimeB = findLifetime((uintptr_t)coreB);
        require(romRefusalSticky && coreB && lifetimeB &&
                lifetimeB->attachment != exposedAttachment && !lifetimeB->romAliasExposed &&
                loadReference(coreB, arguments[1]) && captureImage(coreB, &sampleB, arguments[2]) &&
                sameImageLifetime(&sampleC),
                "ROM alias refusal survives reset reload until deinit; new owner can sample without reviving old attachment");
        free(ownedRom);

        S10ProbeSetMemoryAliasObserver(observeUnifiedMemoryAlias);
        size_t unavailableLength = 99;
        uint64_t generationBeforeUnavailable = lifetimeB->generation;
        unsigned notificationsBeforeUnavailable = memoryAliasNotifications;
        require(!coreB->getMemoryBlock(coreB, SIZE_MAX, &unavailableLength) && unavailableLength == 99 &&
                lifetimeB->generation == generationBeforeUnavailable && !lifetimeB->memoryAliasExposed &&
                memoryAliasNotifications == notificationsBeforeUnavailable &&
                sameImageLifetime(&sampleB) && sameImageLifetime(&sampleC),
                "unavailable memory block returns NULL without tainting either fixture owner");
        const struct {
                size_t id;
                uint32_t address;
                const char* exposure;
                const char* persistence;
        } memoryAliases[] = {
                { GB_REGION_VRAM, GB_BASE_VRAM,
                        "VRAM alias invalidates before return without partial fixture output",
                        "VRAM alias refusal persists through mutation/reset/reload until fresh owner" },
                { GB_REGION_EXTERNAL_RAM, GB_BASE_EXTERNAL_RAM,
                        "SRAM alias invalidates before return without partial fixture output",
                        "SRAM alias refusal persists through mutation/reset/reload until fresh owner" },
                { GB_BASE_OAM, GB_BASE_OAM,
                        "OAM alias invalidates before return without partial fixture output",
                        "OAM alias refusal persists through mutation/reset/reload until fresh owner" },
                { GB_BASE_HRAM, GB_BASE_HRAM,
                        "HRAM alias invalidates before return without partial fixture output",
                        "HRAM alias refusal persists through mutation/reset/reload until fresh owner" }
        };
        for (size_t caseIndex = 0; caseIndex < sizeof(memoryAliases) / sizeof(memoryAliases[0]); ++caseIndex) {
                uint64_t generationBeforeBlock = lifetimeB->generation;
                unsigned writesBeforeBlock = writeNotifications;
                unsigned aliasesBeforeBlock = memoryAliasNotifications;
                memoryAliasWitness = &sampleB;
                size_t blockLength = 0;
                unsigned char* blockAlias = coreB->getMemoryBlock(coreB, memoryAliases[caseIndex].id, &blockLength);
                if (!blockAlias || !blockLength) return 2;
                unsigned char byteBeforeBlock = blockAlias[0];
                struct ImageSample blockedBlock = { 0 };
                unsigned char blockedBlockBefore[sizeof(blockedBlock)];
                memcpy(blockedBlockBefore, &blockedBlock, sizeof(blockedBlock));
                require(!sameImageLifetime(&sampleB) && lifetimeB->generation == generationBeforeBlock + 1 &&
                        lifetimeB->memoryAliasExposed && memoryAliasInvalidatedAtEntry &&
                        memoryAliasNotifications == aliasesBeforeBlock + 1 && lastMemoryAliasId == memoryAliases[caseIndex].id &&
                        !captureImage(coreB, &blockedBlock, arguments[2]) &&
                        !memcmp(&blockedBlock, blockedBlockBefore, sizeof(blockedBlock)) &&
                        writeNotifications == writesBeforeBlock && sameImageLifetime(&sampleC),
                        memoryAliases[caseIndex].exposure);
                blockAlias[0] = byteBeforeBlock ^ 0x80;
                unsigned char observedByte = memoryAliases[caseIndex].id == GB_REGION_EXTERNAL_RAM ?
                        savedataByte(coreB) : (unsigned char)coreB->rawRead8(coreB, memoryAliases[caseIndex].address, 0);
                bool actualMutation = observedByte == (byteBeforeBlock ^ 0x80);
                blockAlias[0] = byteBeforeBlock;
                coreB->reset(coreB);
                coreB->unloadROM(coreB);
                bool blockReloaded = loadReference(coreB, arguments[1]);
                bool blockRefusalSticky = blockReloaded && actualMutation &&
                        lifetimeB->memoryAliasExposed && memoryAliasNotifications == aliasesBeforeBlock + 1 &&
                        !captureImage(coreB, &blockedBlock, arguments[2]) &&
                        !memcmp(&blockedBlock, blockedBlockBefore, sizeof(blockedBlock)) &&
                        !sameImageLifetime(&sampleB) && writeNotifications == writesBeforeBlock &&
                        sameImageLifetime(&sampleC);
                struct ImageSample exposedBlockSample = sampleB;
                destroyCore(coreB);
                coreB = createInitializedCore();
                lifetimeB = findLifetime((uintptr_t)coreB);
                require(blockRefusalSticky && coreB && lifetimeB &&
                        !lifetimeB->memoryAliasExposed &&
                        loadReference(coreB, arguments[1]) && captureImage(coreB, &sampleB, arguments[2]) &&
                        !sameImageLifetime(&exposedBlockSample) && sameImageLifetime(&sampleC),
                        memoryAliases[caseIndex].persistence);
        }

        const struct {
                void (*run)(struct mCore*);
                bool nested;
                const char* store;
                const char* barrier;
        } executions[] = {
                { coreB->step, false, "step executes actual HRAM instruction storing WRAM without wrapper notification",
                        "step barrier refuses capture through exit and publishes one new fixture epoch" },
                { coreB->runLoop, false, "runLoop executes actual HRAM program storing WRAM without wrapper notification",
                        "runLoop barrier refuses capture through exit and publishes one new fixture epoch" },
                { coreB->runFrame, false, "runFrame executes actual HRAM program storing WRAM without wrapper notification",
                        "runFrame barrier refuses capture through exit and publishes one new fixture epoch" },
                { coreB->step, true, "nested step executes actual HRAM store without wrapper notification",
                        "nested step preserves outer execution barrier and advances epoch only once" }
        };
        S10ProbeSetExecutionObserver(observeUnifiedExecution);
        S10ProbeSetCpuExecutionObserver(observeUnifiedCpuExecution);
        for (size_t caseIndex = 0; caseIndex < sizeof(executions) / sizeof(executions[0]); ++caseIndex) {
                if (!loadReference(coreB, arguments[1])) return 2;
                if (executions[caseIndex].run == coreB->runLoop) coreB->runLoop(coreB);
                S10ProbeSetWriteObserver(NULL);
                const unsigned char program[] = { 0xEA, 0x56, 0xD3, 0x18, 0xFE };
                for (size_t byteIndex = 0; byteIndex < sizeof(program); ++byteIndex)
                        coreB->busWrite8(coreB, 0xFF80 + (uint32_t)byteIndex, program[byteIndex]);
                coreB->busWrite8(coreB, 0xD356, 0x12);
                S10ProbeSetWriteObserver(observeUnifiedWrite);
                if (!coreB->writeRegister(coreB, "pc", 0xFF80) ||
                        !coreB->writeRegister(coreB, "a", 0x67) || !captureImage(coreB, &sampleB, arguments[2])) return 2;
                executionWitness = &sampleB;
                nestExecution = executions[caseIndex].nested;
                executionEntryBlocked = executionExitBlocked = false;
                uint64_t generationBeforeExecution = lifetimeB->generation;
                unsigned beginsBeforeExecution = executionBegins;
                unsigned endsBeforeExecution = executionEnds;
                unsigned writesBeforeExecution = writeNotifications;
                executions[caseIndex].run(coreB);
                require(coreB->busRead8(coreB, 0xD356) == 0x67 &&
                        writeNotifications == writesBeforeExecution && sampleB.capture.ram[0] == 0x12 &&
                        sameImageLifetime(&sampleC), executions[caseIndex].store);
                unsigned expectedCalls = executions[caseIndex].nested ? 2 : 1;
                require(executionBegins == beginsBeforeExecution + expectedCalls && executionEnds == endsBeforeExecution + expectedCalls &&
                        !lifetimeB->executionDepth && lifetimeB->generation == generationBeforeExecution + 1 &&
                        executionEntryBlocked && executionExitBlocked && executionExitRam == 0x67 &&
                        !sameImageLifetime(&sampleB) && captureImage(coreB, &afterWriteSample, arguments[2]) &&
                        afterWriteSample.capture.ram[0] == 0x67 && sameImageLifetime(&sampleC),
                        executions[caseIndex].barrier);
                sampleB = afterWriteSample;
        }
        nestExecution = false;

        const struct {
                const char* name;
                int32_t input;
                int32_t expected;
                bool accepted;
        } registers[] = {
                { "b", 0x167, 0x67, true }, { "c", 0x178, 0x78, true },
                { "d", 0x189, 0x89, true }, { "e", 0x19A, 0x9A, true },
                { "h", 0x1AB, 0xAB, true }, { "l", 0x1BC, 0xBC, true },
                { "a", 0x1CD, 0xCD, true }, { "f", 0x1FF, 0xF0, true },
                { "bc", -1, 0xFFFF, true }, { "de", 0x12345, 0x2345, true },
                { "hl", 0x13456, 0x3456, true }, { "af", 0x12345, 0x2340, true },
                { "pc", 0x1FF80, 0xFF80, true }, { "sp", 0x1FFFE, 0xFFFE, true },
                { "unknown", 0x12, 0, false }, { "A", 0x12, 0, false },
                { "", 0x12, 0, false }
        };
        for (size_t caseIndex = 0; caseIndex < sizeof(registers) / sizeof(registers[0]); ++caseIndex) {
                if (!captureImage(coreB, &sampleB, arguments[2])) return 2;
                executionWitness = &sampleB;
                registerTarget = registers[caseIndex].accepted ? registers[caseIndex].name : "a";
                int32_t beforeRegister;
                if (!coreB->readRegister(coreB, registerTarget, &beforeRegister)) return 2;
                int32_t expectedRegister = registers[caseIndex].accepted ? registers[caseIndex].expected : beforeRegister;
                uint64_t beforeGeneration = lifetimeB->generation;
                unsigned beforeBegins = executionBegins;
                unsigned beforeEnds = executionEnds;
                unsigned beforeWrites = writeNotifications;
                executionEntryBlocked = executionExitBlocked = false;
                registerAtEntry = registerAtExit = -2;
                bool written = coreB->writeRegister(coreB, registers[caseIndex].name, registers[caseIndex].input);
                int32_t afterRegister;
                printf("OBSERVE: register write name='%s' input=%d\n", registers[caseIndex].name, registers[caseIndex].input);
                require(written == registers[caseIndex].accepted &&
                        coreB->readRegister(coreB, registerTarget, &afterRegister) && afterRegister == expectedRegister &&
                        writeNotifications == beforeWrites && sameImageLifetime(&sampleC),
                        "register write preserves actual masks or rejection without memory-wrapper notification");
                require(executionBegins == beforeBegins + 1 && executionEnds == beforeEnds + 1 &&
                        !lifetimeB->executionDepth && lifetimeB->generation == beforeGeneration + 1 &&
                        executionEntryBlocked && executionExitBlocked && registerAtEntry == beforeRegister &&
                        registerAtExit == expectedRegister && !sameImageLifetime(&sampleB) &&
                        captureImage(coreB, &afterWriteSample, arguments[2]) &&
                        afterWriteSample.capture.ram[0] == sampleB.capture.ram[0] && sameImageLifetime(&sampleC),
                        "register write attempt keeps capture blocked through exit and advances one fixture epoch");
                sampleB = afterWriteSample;
        }
        registerTarget = NULL;
        unsigned beforeReadBegins = executionBegins;
        unsigned beforeReadEnds = executionEnds;
        uint64_t beforeReadGeneration = lifetimeB->generation;
        int32_t readOnlyBaseline;
        int32_t readOnlyRegister;
        require(coreB->readRegister(coreB, "a", &readOnlyBaseline) &&
                coreB->readRegister(coreB, "A", &readOnlyRegister) && readOnlyRegister == readOnlyBaseline &&
                executionBegins == beforeReadBegins && executionEnds == beforeReadEnds &&
                lifetimeB->generation == beforeReadGeneration && sameImageLifetime(&sampleB) && sameImageLifetime(&sampleC),
                "read-only register query stays case-insensitive without execution notification or epoch change");

        const struct {
                void (*run)(struct SM83Core*);
                const char* store;
                const char* barrier;
        } directExecutions[] = {
                { SM83Tick, "direct SM83Tick executes actual HRAM store without mCore notification",
                        "direct SM83Tick refuses capture through exit and advances each standalone epoch" },
                { SM83Run, "direct SM83Run executes actual HRAM store without mCore notification",
                        "direct SM83Run refuses capture through exit and advances each standalone epoch" }
        };
        for (size_t caseIndex = 0; caseIndex < sizeof(directExecutions) / sizeof(directExecutions[0]); ++caseIndex) {
                if (!loadReference(coreB, arguments[1])) return 2;
                coreB->runLoop(coreB);
                S10ProbeSetWriteObserver(NULL);
                const unsigned char program[] = { 0xEA, 0x56, 0xD3, 0x18, 0xFE };
                for (size_t byteIndex = 0; byteIndex < sizeof(program); ++byteIndex)
                        coreB->busWrite8(coreB, 0xFF80 + (uint32_t)byteIndex, program[byteIndex]);
                coreB->busWrite8(coreB, 0xD356, 0x12);
                S10ProbeSetWriteObserver(observeUnifiedWrite);
                if (!coreB->writeRegister(coreB, "pc", 0xFF80) ||
                        !coreB->writeRegister(coreB, "a", 0x67) || !captureImage(coreB, &sampleB, arguments[2])) return 2;
                executionWitness = &sampleB;
                uint64_t beforeGeneration = lifetimeB->generation;
                unsigned beforeBegins = executionBegins;
                unsigned beforeEnds = executionEnds;
                unsigned beforeWrites = writeNotifications;
                unsigned calls = 0;
                unsigned beforeCpuBegins = cpuExecutionBegins;
                unsigned beforeCpuEnds = cpuExecutionEnds;
                cpuEntryBlocked = cpuExitBlocked = true;
                while (calls < 128 && coreB->busRead8(coreB, 0xD356) != 0x67) {
                        directExecutions[caseIndex].run(coreB->cpu);
                        ++calls;
                }
                require(calls && coreB->busRead8(coreB, 0xD356) == 0x67 &&
                        executionBegins == beforeBegins && executionEnds == beforeEnds &&
                        writeNotifications == beforeWrites && sampleB.capture.ram[0] == 0x12 && sameImageLifetime(&sampleC),
                        directExecutions[caseIndex].store);
                require(!lifetimeB->executionDepth && lifetimeB->generation == beforeGeneration + calls &&
                        cpuExecutionBegins == beforeCpuBegins + calls && cpuExecutionEnds == beforeCpuEnds + calls &&
                        cpuEntryBlocked && cpuExitBlocked &&
                        !sameImageLifetime(&sampleB) && captureImage(coreB, &afterWriteSample, arguments[2]) &&
                        afterWriteSample.capture.ram[0] == 0x67 && sameImageLifetime(&sampleC),
                        directExecutions[caseIndex].barrier);
                sampleB = afterWriteSample;
        }

        for (size_t caseIndex = 0; caseIndex < 3; ++caseIndex) {
                if (caseIndex != 1) coreB->reset(coreB);
                struct SM83Core* cpu = coreB->cpu;
                bool pendingBefore = cpu->irqPending;
                if (pendingBefore != (caseIndex == 1) || !captureImage(coreB, &sampleB, arguments[2])) return 2;
                executionWitness = &sampleB;
                uint64_t beforeGeneration = lifetimeB->generation;
                unsigned beforeCpuBegins = cpuExecutionBegins;
                unsigned beforeCpuEnds = cpuExecutionEnds;
                unsigned beforeBegins = executionBegins;
                unsigned beforeEnds = executionEnds;
                unsigned beforeWrites = writeNotifications;
                cpuEntryBlocked = cpuExitBlocked = true;
                traceCpuIRQ = true;
                nestCpuIRQ = caseIndex == 2;
                SM83RaiseIRQ(cpu);
                traceCpuIRQ = nestCpuIRQ = false;
                printf("OBSERVE: IRQ case=%zu before=%d after=%d\n", caseIndex, pendingBefore, cpu->irqPending);
                require(cpu->irqPending && executionBegins == beforeBegins && executionEnds == beforeEnds &&
                        writeNotifications == beforeWrites && sameImageLifetime(&sampleC),
                        "direct IRQ request sets or retains actual pending flag without mCore notification");
                unsigned expectedCalls = caseIndex == 2 ? 2 : 1;
                require(cpuExecutionBegins == beforeCpuBegins + expectedCalls &&
                        cpuExecutionEnds == beforeCpuEnds + expectedCalls && cpuEntryBlocked && cpuExitBlocked &&
                        irqAtEntry == pendingBefore && irqAtExit && !lifetimeB->executionDepth &&
                        lifetimeB->generation == beforeGeneration + 1 && !sameImageLifetime(&sampleB) &&
                        captureImage(coreB, &afterWriteSample, arguments[2]) &&
                        afterWriteSample.capture.ram[0] == sampleB.capture.ram[0] && sameImageLifetime(&sampleC),
                        "IRQ barrier refuses capture through exit with one outer epoch even for repeat or nested requests");
                sampleB = afterWriteSample;
        }

        resetCore = coreB;
        struct SM83Core* resetCpu = coreB->cpu;
        nativeBoardReset = resetCpu->irqh.reset;
        resetCpu->irqh.reset = observeBoardReset;
        for (size_t caseIndex = 0; caseIndex < 3; ++caseIndex) {
                if (caseIndex != 2) {
                        if (!coreB->writeRegister(coreB, "pc", 0xFF80)) return 2;
                        SM83RaiseIRQ(resetCpu);
                }
                if (!captureImage(coreB, &sampleB, arguments[2])) return 2;
                executionWitness = &sampleB;
                uint64_t beforeGeneration = lifetimeB->generation;
                unsigned beforeCpuBegins = cpuExecutionBegins;
                unsigned beforeCpuEnds = cpuExecutionEnds;
                unsigned beforeBegins = executionBegins;
                unsigned beforeEnds = executionEnds;
                unsigned beforeResets = lifetimeB->resets;
                unsigned beforeBoardCalls = boardResetCalls;
                unsigned beforeWrites = writeNotifications;
                cpuEntryBlocked = cpuExitBlocked = boardEntryBlocked = boardExitBlocked = true;
                executionEntryBlocked = executionExitBlocked = false;
                if (caseIndex == 1) coreB->reset(coreB);
                else SM83Reset(resetCpu);
                printf("OBSERVE: reset case=%zu pc=%u pending=%d\n", caseIndex, resetCpu->pc, resetCpu->irqPending);
                require(resetCpu->pc != 0xFF80 && !resetCpu->irqPending &&
                        resetCpu->executionState == SM83_CORE_FETCH && boardResetCalls == beforeBoardCalls + 1 &&
                        lifetimeB->resets == beforeResets + (caseIndex == 1 ? 1 : 0) &&
                        writeNotifications == beforeWrites && sameImageLifetime(&sampleC),
                        "CPU or mCore reset invokes actual board reset and clears pending CPU state");
                unsigned expectedCoreCalls = caseIndex == 1 ? 1 : 0;
                require(cpuExecutionBegins == beforeCpuBegins + 2 && cpuExecutionEnds == beforeCpuEnds + 2 &&
                        executionBegins == beforeBegins + expectedCoreCalls && executionEnds == beforeEnds + expectedCoreCalls &&
                        cpuEntryBlocked && cpuExitBlocked && boardEntryBlocked && boardExitBlocked &&
                        executionEntryBlocked && executionExitBlocked && !lifetimeB->executionDepth &&
                        lifetimeB->generation == beforeGeneration + 1 && !sameImageLifetime(&sampleB) &&
                        captureImage(coreB, &afterWriteSample, arguments[2]) &&
                        afterWriteSample.capture.ram[0] == (unsigned char)coreB->busRead8(coreB, 0xD356) &&
                        sameImageLifetime(&sampleC),
                        "complete reset barrier spans board callback and shares one epoch with mCore reset attribution");
                sampleB = afterWriteSample;
        }
        resetCpu->irqh.reset = nativeBoardReset;

        nativeActiveRegion = resetCpu->memory.setActiveRegion;
        resetCpu->memory.setActiveRegion = observeResetActiveRegion;
        for (size_t caseIndex = 0; caseIndex < 2; ++caseIndex) {
                struct GB* board = coreB->board;
                if (!caseIndex) {
                        if (!coreB->writeRegister(coreB, "pc", 0xFF80)) return 2;
                        SM83RaiseIRQ(resetCpu);
                        board->cpuBlocked = true;
                        board->earlyExit = true;
                        board->doubleSpeed = 1;
                }
                if (!captureImage(coreB, &sampleB, arguments[2])) return 2;
                executionWitness = &sampleB;
                uint64_t beforeGeneration = lifetimeB->generation;
                unsigned beforeCpuBegins = cpuExecutionBegins;
                unsigned beforeCpuEnds = cpuExecutionEnds;
                unsigned beforeBegins = executionBegins;
                unsigned beforeEnds = executionEnds;
                unsigned beforeResets = lifetimeB->resets;
                unsigned beforeWrites = writeNotifications;
                unsigned beforeRegionCalls = boardRegionCalls;
                boardRegionBlocked = true;
                cpuEntryBlocked = cpuExitBlocked = true;
                executionEntryBlocked = executionExitBlocked = false;
                GBReset(resetCpu);
                printf("OBSERVE: direct board reset case=%zu pc=%u pending=%d blocked=%d speed=%d\n",
                        caseIndex, resetCpu->pc, resetCpu->irqPending, board->cpuBlocked, board->doubleSpeed);
                require(resetCpu->pc == 0x100 && !resetCpu->irqPending && !board->cpuBlocked &&
                        !board->earlyExit && !board->doubleSpeed && lifetimeB->resets == beforeResets &&
                        writeNotifications == beforeWrites && sameImageLifetime(&sampleC),
                        "direct board reset changes actual board and PC without mCore reset notification");
                require(cpuExecutionBegins == beforeCpuBegins + 1 && cpuExecutionEnds == beforeCpuEnds + 1 &&
                        executionBegins == beforeBegins && executionEnds == beforeEnds &&
                        cpuEntryBlocked && cpuExitBlocked && executionEntryBlocked && executionExitBlocked &&
                        boardRegionBlocked && boardRegionCalls == beforeRegionCalls + 1 &&
                        !lifetimeB->executionDepth && lifetimeB->generation == beforeGeneration + 1 &&
                        !sameImageLifetime(&sampleB) && captureImage(coreB, &afterWriteSample, arguments[2]) &&
                        afterWriteSample.capture.ram[0] == (unsigned char)coreB->busRead8(coreB, 0xD356) &&
                        sameImageLifetime(&sampleC),
                        "direct and repeated board reset refuse capture through exit and invalidate one outer epoch");
                sampleB = afterWriteSample;
        }
        resetCpu->memory.setActiveRegion = nativeActiveRegion;
        resetCore = NULL;

        if (!captureImage(coreC, &sampleC, arguments[3])) return 2;
        uint64_t generationBeforeAlias = lifetimeC->generation;
        unsigned notificationsBeforeAlias = writeNotifications;
        unsigned char byteBeforeAlias = sampleC.capture.ram[0];
        aliasWitness = &sampleC;
        S10ProbeSetWramAliasObserver(observeUnifiedWramAlias);
        size_t aliasLength = 0;
        unsigned char* ramAlias = coreC->getMemoryBlock(coreC, GB_REGION_WORKING_RAM_BANK0, &aliasLength);
        size_t aliasOffset = 0xD356 - GB_BASE_WORKING_RAM_BANK0;
        if (!ramAlias || aliasLength <= aliasOffset) return 2;
        struct ImageSample blockedAlias = { 0 };
        blockedAlias.ownerKey = 42;
        unsigned char blockedAliasBefore[sizeof(blockedAlias)];
        memcpy(blockedAliasBefore, &blockedAlias, sizeof(blockedAlias));
        ramAlias[aliasOffset] = byteBeforeAlias ^ 0x80;
        require(coreC->busRead8(coreC, 0xD356) == (byteBeforeAlias ^ 0x80) &&
                !captureImage(coreC, &blockedAlias, arguments[3]) &&
                !memcmp(&blockedAlias, blockedAliasBefore, sizeof(blockedAlias)) &&
                sampleC.capture.ram[0] == byteBeforeAlias &&
                lifetimeC->generation == generationBeforeAlias + 1 &&
                aliasNotifications == 1 && aliasInvalidatedAtEntry && lifetimeC->wramAliasExposed &&
                writeNotifications == notificationsBeforeAlias && !sameImageLifetime(&sampleC) &&
                sameImageLifetime(&sampleB),
                "WRAM alias exposure invalidates before return and refuses fixture capture without output");
        ramAlias[aliasOffset] = byteBeforeAlias;
        bool aliasRestored = coreC->busRead8(coreC, 0xD356) == byteBeforeAlias;
        coreC->reset(coreC);
        require(aliasRestored && !captureImage(coreC, &blockedAlias, arguments[3]) &&
                !memcmp(&blockedAlias, blockedAliasBefore, sizeof(blockedAlias)) &&
                sampleC.capture.ram[0] == byteBeforeAlias &&
                lifetimeC->generation == generationBeforeAlias + 2 && lifetimeC->wramAliasExposed &&
                aliasNotifications == 1 && writeNotifications == notificationsBeforeAlias &&
                !sameImageLifetime(&sampleC) &&
                sameImageLifetime(&sampleB),
                "WRAM alias refusal persists through retained mutation and reset without affecting another core");

    lifetimeC->generation = UINT64_MAX;
    coreC->reset(coreC);
    coreC->unloadROM(coreC);
    bool reloadedAtExhaustion = loadReference(coreC, arguments[1]);
    coreC->busWrite8(coreC, 0xD356, 0x45);
    require(reloadedAtExhaustion && lifetimeC->generation == UINT64_MAX &&
            writeNotifications == 7 &&
            lifetimeC->exhausted && lifetimeC->wramAliasExposed && !captureImage(coreC, &sampleC, arguments[2]) &&
            sameImageLifetime(&sampleB),
            "unified exhaustion remains sticky through reset unload reload and direct write without affecting another core");
    destroyCore(coreC);
    struct mCore* patchCore = createInitializedCore();
    if (!patchCore || !loadReference(patchCore, arguments[1])) return 2;
    struct Lifetime* patchLifetime = findLifetime((uintptr_t)patchCore);
    struct ImageSample patchSample = { 0 };
    size_t originalRomLength = S10ProbeCopyRom(patchCore, NULL, 0);
    unsigned char* originalRom = originalRomLength ? malloc(originalRomLength) : NULL;
    if (!patchLifetime || originalRomLength != IMAGE_SIZE || !originalRom ||
        S10ProbeCopyRom(patchCore, originalRom, originalRomLength) != originalRomLength ||
        !captureImage(patchCore, &patchSample, arguments[2])) return 2;
    unsigned char ipsBytes[] = {
        'P', 'A', 'T', 'C', 'H', 0x00, 0x01, 0x50, 0x00, 0x01, 0x00, 'E', 'O', 'F'
    };
    ipsBytes[10] = originalRom[0x150] ^ 0x80;
    free(originalRom);
    struct VFile* ipsFile = VFileMemChunk(NULL, 0);
    if (!ipsFile || ipsFile->write(ipsFile, ipsBytes, sizeof(ipsBytes)) != sizeof(ipsBytes) ||
        ipsFile->seek(ipsFile, 0, SEEK_SET) != 0) {
        if (ipsFile) ipsFile->close(ipsFile);
        return 2;
    }
    patchWitness = &patchSample;
    patchEntryBlocked = patchExitBlocked = true;
    uint64_t generationBeforePatch = patchLifetime->generation;
    bool patchApplied = patchCore->loadPatch(patchCore, ipsFile);
    ipsFile->close(ipsFile);
    size_t patchedRomLength = S10ProbeCopyRom(patchCore, NULL, 0);
    unsigned char* patchedRom = patchedRomLength ? malloc(patchedRomLength) : NULL;
    bool patchedRomCopied = patchedRom &&
            S10ProbeCopyRom(patchCore, patchedRom, patchedRomLength) == patchedRomLength;
    bool actualPatchApplied = patchedRomCopied && patchedRomLength > IMAGE_SIZE &&
            patchedRom[0x150] == ipsBytes[10];
    free(patchedRom);
    struct ImageSample refusedPatchCapture = { 0 };
    unsigned char refusedPatchBefore[sizeof(refusedPatchCapture)];
    memcpy(refusedPatchBefore, &refusedPatchCapture, sizeof(refusedPatchCapture));
    bool patchCaptureAccepted = captureImage(patchCore, &refusedPatchCapture, arguments[2]);
    require(patchApplied && actualPatchApplied,
            "actual mCore loadPatch changes the active ROM copy");
    require(patchBegins == 1 && patchEnds == 1 && patchEntryBlocked && patchExitBlocked &&
            patchLifetime->generation == generationBeforePatch + 1 && !patchLifetime->active &&
            !patchLifetime->imageReady && !patchLifetime->ramInitialized &&
            !sameImageLifetime(&patchSample) && !patchCaptureAccepted &&
            !memcmp(&refusedPatchCapture, refusedPatchBefore, sizeof(refusedPatchCapture)),
            "ROM patch invalidates prior attribution and refuses capture until fresh image validation");
    patchWitness = NULL;
    if (!loadReference(patchCore, arguments[1])) return 2;
    struct ImageSample cheatSample = { 0 };
    if (!captureImage(patchCore, &cheatSample, arguments[2])) return 2;
    struct mCheatDevice* cheatDevice = patchCore->cheatDevice(patchCore);
    struct mCheatSet* cheatSet = cheatDevice ? cheatDevice->createSet(cheatDevice, "S10 ROM patch") : NULL;
    if (!cheatSet) return 2;
    struct mCheatPatch* cheatPatch = mCheatPatchListAppend(&cheatSet->romPatches);
    if (!cheatPatch) return 2;
    unsigned char originalCheatByte = (unsigned char)patchCore->rawRead8(patchCore, 0x150, -1);
    cheatPatch->address = 0x150;
    cheatPatch->segment = -1;
    cheatPatch->value = originalCheatByte ^ 0x80;
    cheatPatch->width = 1;
    cheatPatch->applied = false;
    cheatPatch->checkValue = 0;
    cheatPatch->check = false;
    mCheatAddSet(cheatDevice, cheatSet);
    writeWitness = &cheatSample;
    writeInvalidatedAtEntry = false;
    unsigned writesBeforeCheat = writeNotifications;
    uint64_t generationBeforeCheat = patchLifetime->generation;
    cheatSet->enabled = true;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    mCheatRefresh(cheatDevice, cheatSet);
    unsigned char patchedCheatByte = (unsigned char)patchCore->rawRead8(patchCore, 0x150, -1);
    require(cheatPatch->applied && patchedCheatByte == cheatPatch->value,
            "mCheatRefresh changes the actual ROM byte through the cheat patch path");
    require(cheatPatch->applied && patchedCheatByte == cheatPatch->value &&
            writeNotifications == writesBeforeCheat + 1 &&
            patchLifetime->generation == generationBeforeCheat + 1 &&
            writeInvalidatedAtEntry && romBeforeWrite == originalCheatByte &&
            !sameImageLifetime(&cheatSample),
            "mCheatRefresh applies ROM patch through raw-write invalidation before mutation");
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    cheatSet->enabled = false;
    writeInvalidatedAtEntry = false;
    mCheatRefresh(cheatDevice, cheatSet);
    unsigned char restoredCheatByte = (unsigned char)patchCore->rawRead8(patchCore, 0x150, -1);
    require(!cheatPatch->applied && restoredCheatByte == originalCheatByte &&
            writeNotifications == writesBeforeCheat + 2 &&
            patchLifetime->generation == generationBeforeCheat + 2 &&
            writeInvalidatedAtEntry && romBeforeWrite == patchedCheatByte &&
            !sameImageLifetime(&cheatSample),
            "mCheatRefresh removes ROM patch through raw-write invalidation before mutation");
    struct ImageSample memoryCheatSample = { 0 };
    struct mCheatSet* memoryCheatSet = cheatDevice->createSet(cheatDevice, "S10 RAM cheat");
    if (!memoryCheatSet || !captureImage(patchCore, &memoryCheatSample, arguments[2])) return 2;
    struct mCheat* memoryCheat = mCheatListAppend(&memoryCheatSet->list);
    if (!memoryCheat) return 2;
    unsigned char originalCheatRamByte = (unsigned char)patchCore->busRead8(patchCore, 0xD356);
    memoryCheat->type = CHEAT_ASSIGN;
    memoryCheat->width = 1;
    memoryCheat->address = 0xD356;
    memoryCheat->operand = originalCheatRamByte ^ 0x80;
    memoryCheat->repeat = 1;
    memoryCheat->negativeRepeat = 0;
    memoryCheat->addressOffset = 0;
    memoryCheat->operandOffset = 0;
    mCheatAddSet(cheatDevice, memoryCheatSet);
    writeWitness = &memoryCheatSample;
    writeInvalidatedAtEntry = false;
    unsigned writesBeforeMemoryCheat = writeNotifications;
    uint64_t generationBeforeMemoryCheat = patchLifetime->generation;
    memoryCheatSet->enabled = true;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    mCheatRefresh(cheatDevice, memoryCheatSet);
    unsigned char patchedCheatRamByte = (unsigned char)patchCore->busRead8(patchCore, 0xD356);
    require(patchedCheatRamByte == memoryCheat->operand,
            "mCheatRefresh changes actual RAM through its ordinary cheat path");
    require(writeNotifications == writesBeforeMemoryCheat + 1 &&
            patchLifetime->generation == generationBeforeMemoryCheat + 1 &&
            writeInvalidatedAtEntry && patchLifetime->ramBeforeMutation == originalCheatRamByte &&
            !sameImageLifetime(&memoryCheatSample),
            "mCheatRefresh RAM write invalidates prior attribution before mutation");
    writeWitness = NULL;
    struct GB* memoryOnlyBoard = patchCore->board;
    bool memoryOnlyPath = memoryOnlyBoard && !memoryOnlyBoard->sramVf;
    require(memoryOnlyPath && memoryOnlyBoard->memory.sram,
            "savedata writeback fixture uses memory-only SRAM without a backing VFile");
    if (!memoryOnlyPath || !memoryOnlyBoard->memory.sram) return 2;
    struct ImageSample memoryOnlySavedataSample = { 0 };
    if (!captureImage(patchCore, &memoryOnlySavedataSample, arguments[2])) return 2;
    void* memoryOnlySavedataBaseline = NULL;
    size_t memoryOnlySavedataSize = patchCore->savedataClone(
            patchCore, &memoryOnlySavedataBaseline);
    if (!memoryOnlySavedataSize || !memoryOnlySavedataBaseline) return 2;
    unsigned char* memoryOnlySavedataBuffer = malloc(memoryOnlySavedataSize);
    if (!memoryOnlySavedataBuffer) {
        free(memoryOnlySavedataBaseline);
        return 2;
    }
    memcpy(memoryOnlySavedataBuffer, memoryOnlySavedataBaseline, memoryOnlySavedataSize);
    unsigned char memoryOnlySavedataByteBefore = memoryOnlySavedataBuffer[0];
    memoryOnlySavedataBuffer[0] ^= 0x10;
    unsigned memoryOnlyRestoreBeginsBefore = patchLifetime->savedataRestoreBegins;
    unsigned memoryOnlyRestoreEndsBefore = patchLifetime->savedataRestoreEnds;
    unsigned writesBeforeMemoryOnlyRestore = writeNotifications;
    uint64_t generationBeforeMemoryOnlyRestore = patchLifetime->generation;
    savedataMutationWitness = &memoryOnlySavedataSample;
    savedataMutationEntryBlocked = false;
    bool memoryOnlySavedataRestored = patchCore->savedataRestore(
            patchCore, memoryOnlySavedataBuffer, memoryOnlySavedataSize, true);
    savedataMutationWitness = NULL;
    void* memoryOnlySavedataActual = NULL;
    size_t memoryOnlySavedataActualSize = patchCore->savedataClone(
            patchCore, &memoryOnlySavedataActual);
    bool actualMemoryOnlySavedata = memoryOnlySavedataRestored &&
            memoryOnlySavedataActualSize == memoryOnlySavedataSize &&
            memoryOnlySavedataActual &&
            !memcmp(memoryOnlySavedataActual, memoryOnlySavedataBuffer, memoryOnlySavedataSize) &&
            ((unsigned char*)memoryOnlySavedataActual)[0] != memoryOnlySavedataByteBefore;
    require(actualMemoryOnlySavedata,
            "mCore savedataRestore writeback changes memory-backed SRAM without a save file");
    require(patchLifetime->savedataRestoreBegins == memoryOnlyRestoreBeginsBefore + 1 &&
            patchLifetime->savedataRestoreEnds == memoryOnlyRestoreEndsBefore + 1 &&
            patchLifetime->generation == generationBeforeMemoryOnlyRestore + 1 &&
            writeNotifications == writesBeforeMemoryOnlyRestore && !patchLifetime->active &&
            savedataMutationEntryBlocked && !sameImageLifetime(&memoryOnlySavedataSample),
            "memory-only savedataRestore writeback invalidates attribution before mutation");
    struct ImageSample afterMemoryOnlySavedataRestore = { 0 };
    require(captureImage(patchCore, &afterMemoryOnlySavedataRestore, arguments[2]) &&
            sameImageLifetime(&afterMemoryOnlySavedataRestore) &&
            !sameImageLifetime(&memoryOnlySavedataSample),
            "fresh sample is available after memory-only savedataRestore writeback");
    free(memoryOnlySavedataBaseline);
    free(memoryOnlySavedataActual);
    free(memoryOnlySavedataBuffer);
    void* originalSavedata = NULL;
    size_t savedataSize = patchCore->savedataClone(patchCore, &originalSavedata);
    if (!savedataSize || !originalSavedata) return 2;
    unsigned char* modifiedSavedata = malloc(savedataSize);
    if (!modifiedSavedata) {
        free(originalSavedata);
        return 2;
    }
    memcpy(modifiedSavedata, originalSavedata, savedataSize);
    modifiedSavedata[0] ^= 0x80;
    struct ImageSample savedataSample = { 0 };
    if (!captureImage(patchCore, &savedataSample, arguments[2])) return 2;
    unsigned savedataBeginsBefore = patchLifetime->savedataRestoreBegins;
    unsigned savedataEndsBefore = patchLifetime->savedataRestoreEnds;
    unsigned writesBeforeSavedataRestore = writeNotifications;
    uint64_t generationBeforeSavedataRestore = patchLifetime->generation;
    bool savedataRestored = patchCore->savedataRestore(patchCore, modifiedSavedata, savedataSize, false);
    void* restoredSavedata = NULL;
    size_t restoredSavedataSize = patchCore->savedataClone(patchCore, &restoredSavedata);
    bool actualSavedataChanged = savedataRestored && restoredSavedataSize == savedataSize &&
            restoredSavedata && !memcmp(restoredSavedata, modifiedSavedata, savedataSize);
    require(actualSavedataChanged,
            "mCore savedataRestore changes actual SRAM bytes without writeback");
    require(patchLifetime->savedataRestoreBegins == savedataBeginsBefore + 1 &&
            patchLifetime->savedataRestoreEnds == savedataEndsBefore + 1 &&
            patchLifetime->generation == generationBeforeSavedataRestore + 1 &&
            writeNotifications == writesBeforeSavedataRestore && !patchLifetime->active &&
            !sameImageLifetime(&savedataSample),
            "mCore savedataRestore invalidates attribution without exposing a raw write");
    struct ImageSample afterSavedataRestore = { 0 };
    require(captureImage(patchCore, &afterSavedataRestore, arguments[2]) &&
            sameImageLifetime(&afterSavedataRestore) && !sameImageLifetime(&savedataSample),
            "fresh ROM/RAM sample is available after savedata restore completes");
    struct ImageSample savedataLoadSample = { 0 };
    if (!captureImage(patchCore, &savedataLoadSample, arguments[2])) return 2;
    void* savedataLoadBaseline = NULL;
    size_t savedataLoadSize = patchCore->savedataClone(patchCore, &savedataLoadBaseline);
    if (!savedataLoadSize || !savedataLoadBaseline) return 2;
    unsigned char* savedataLoadBuffer = malloc(savedataLoadSize);
    if (!savedataLoadBuffer) {
        free(savedataLoadBaseline);
        return 2;
    }
    memcpy(savedataLoadBuffer, savedataLoadBaseline, savedataLoadSize);
    unsigned char savedataLoadByteBefore = savedataLoadBuffer[0];
    savedataLoadBuffer[0] ^= 0x80;
    unsigned char expectedSavedataLoadByte = savedataLoadBuffer[0];
    struct VFile* loadedSaveFile = VFileMemChunk(savedataLoadBuffer, savedataLoadSize);
    if (!loadedSaveFile) {
        free(savedataLoadBaseline);
        free(savedataLoadBuffer);
        return 2;
    }
    unsigned writesBeforeSavedataLoad = writeNotifications;
    unsigned savedataLoadBeginsBefore = patchLifetime->savedataLoadBegins;
    unsigned savedataLoadEndsBefore = patchLifetime->savedataLoadEnds;
    uint64_t generationBeforeSavedataLoad = patchLifetime->generation;
    savedataMutationWitness = &savedataLoadSample;
    savedataMutationEntryBlocked = false;
    bool saveLoaded = patchCore->loadSave(patchCore, loadedSaveFile);
    savedataMutationWitness = NULL;
    void* loadedSavedata = NULL;
    size_t loadedSavedataSize = patchCore->savedataClone(patchCore, &loadedSavedata);
    bool actualSavedataLoaded = saveLoaded && loadedSavedataSize == savedataLoadSize &&
            loadedSavedata && ((unsigned char*)loadedSavedata)[0] == expectedSavedataLoadByte &&
            expectedSavedataLoadByte != savedataLoadByteBefore;
    require(actualSavedataLoaded,
            "mCore loadSave replaces actual SRAM from an in-memory save file");
    require(patchLifetime->generation == generationBeforeSavedataLoad + 1 &&
            patchLifetime->savedataLoadBegins == savedataLoadBeginsBefore + 1 &&
            patchLifetime->savedataLoadEnds == savedataLoadEndsBefore + 1 &&
            writeNotifications == writesBeforeSavedataLoad && !patchLifetime->active &&
            savedataMutationEntryBlocked && !sameImageLifetime(&savedataLoadSample),
            "mCore loadSave invalidates retained attribution before mutation without a raw or bus write");
    struct ImageSample afterSavedataLoad = { 0 };
    require(captureImage(patchCore, &afterSavedataLoad, arguments[2]) &&
            sameImageLifetime(&afterSavedataLoad) && !sameImageLifetime(&savedataLoadSample),
            "fresh sample is available after mCore loadSave completes");
    struct ImageSample savedataWritebackSample = { 0 };
    if (!captureImage(patchCore, &savedataWritebackSample, arguments[2])) return 2;
    void* savedataWritebackBaseline = NULL;
    size_t savedataWritebackSize = patchCore->savedataClone(patchCore, &savedataWritebackBaseline);
    if (!savedataWritebackSize || !savedataWritebackBaseline) return 2;
    unsigned char* savedataWritebackBuffer = malloc(savedataWritebackSize);
    if (!savedataWritebackBuffer) {
        free(savedataWritebackBaseline);
        return 2;
    }
    memcpy(savedataWritebackBuffer, savedataWritebackBaseline, savedataWritebackSize);
    unsigned char savedataWritebackByteBefore = savedataWritebackBuffer[0];
    savedataWritebackBuffer[0] ^= 0x20;
    unsigned savedataRestoreBeginsBeforeWriteback = patchLifetime->savedataRestoreBegins;
    unsigned savedataRestoreEndsBeforeWriteback = patchLifetime->savedataRestoreEnds;
    unsigned writesBeforeSavedataWriteback = writeNotifications;
    uint64_t generationBeforeSavedataWriteback = patchLifetime->generation;
    savedataMutationWitness = &savedataWritebackSample;
    savedataMutationEntryBlocked = false;
    bool savedataWritebackRestored = patchCore->savedataRestore(
            patchCore, savedataWritebackBuffer, savedataWritebackSize, true);
    savedataMutationWitness = NULL;
    void* savedataWritebackActual = NULL;
    size_t savedataWritebackActualSize = patchCore->savedataClone(
            patchCore, &savedataWritebackActual);
    bool actualSavedataWriteback = savedataWritebackRestored &&
            savedataWritebackActualSize == savedataWritebackSize && savedataWritebackActual &&
            !memcmp(savedataWritebackActual, savedataWritebackBuffer, savedataWritebackSize) &&
            ((unsigned char*)savedataWritebackActual)[0] != savedataWritebackByteBefore;
    require(actualSavedataWriteback,
            "mCore savedataRestore writeback changes the active save file and SRAM");
    require(patchLifetime->savedataRestoreBegins == savedataRestoreBeginsBeforeWriteback + 1 &&
            patchLifetime->savedataRestoreEnds == savedataRestoreEndsBeforeWriteback + 1 &&
            patchLifetime->generation == generationBeforeSavedataWriteback + 1 &&
            writeNotifications == writesBeforeSavedataWriteback && !patchLifetime->active &&
            savedataMutationEntryBlocked && !sameImageLifetime(&savedataWritebackSample),
            "mCore savedataRestore writeback invalidates attribution before mutation without a raw or bus write");
    struct ImageSample afterSavedataWriteback = { 0 };
    require(captureImage(patchCore, &afterSavedataWriteback, arguments[2]) &&
            sameImageLifetime(&afterSavedataWriteback) &&
            !sameImageLifetime(&savedataWritebackSample),
            "fresh sample is available after savedataRestore writeback completes");
    free(savedataWritebackBaseline);
    free(savedataWritebackActual);
    free(savedataWritebackBuffer);
    struct ImageSample temporarySaveSample = { 0 };
    if (!captureImage(patchCore, &temporarySaveSample, arguments[2])) return 2;
    void* temporarySaveBaseline = NULL;
    size_t temporarySaveSize = patchCore->savedataClone(patchCore, &temporarySaveBaseline);
    if (!temporarySaveSize || !temporarySaveBaseline) return 2;
    unsigned char* temporarySaveBuffer = malloc(temporarySaveSize);
    if (!temporarySaveBuffer) {
        free(temporarySaveBaseline);
        return 2;
    }
    memcpy(temporarySaveBuffer, temporarySaveBaseline, temporarySaveSize);
    unsigned char temporarySaveByteBefore = temporarySaveBuffer[0];
    temporarySaveBuffer[0] ^= 0x40;
    unsigned char expectedTemporarySaveByte = temporarySaveBuffer[0];
    struct VFile* temporarySaveFile = VFileMemChunk(temporarySaveBuffer, temporarySaveSize);
    if (!temporarySaveFile) {
        free(temporarySaveBaseline);
        free(temporarySaveBuffer);
        return 2;
    }
    unsigned writesBeforeTemporarySave = writeNotifications;
    unsigned temporarySaveBeginsBefore = patchLifetime->savedataLoadBegins;
    unsigned temporarySaveEndsBefore = patchLifetime->savedataLoadEnds;
    uint64_t generationBeforeTemporarySave = patchLifetime->generation;
    savedataMutationWitness = &temporarySaveSample;
    savedataMutationEntryBlocked = false;
    bool temporarySaveLoaded = patchCore->loadTemporarySave(patchCore, temporarySaveFile);
    savedataMutationWitness = NULL;
    void* temporaryLoadedSavedata = NULL;
    size_t temporaryLoadedSavedataSize = patchCore->savedataClone(patchCore, &temporaryLoadedSavedata);
    bool actualTemporarySavedataLoaded = temporarySaveLoaded &&
            temporaryLoadedSavedataSize == temporarySaveSize && temporaryLoadedSavedata &&
            ((unsigned char*)temporaryLoadedSavedata)[0] == expectedTemporarySaveByte &&
            expectedTemporarySaveByte != temporarySaveByteBefore;
    require(actualTemporarySavedataLoaded,
            "mCore loadTemporarySave exposes actual masked SRAM contents");
    require(patchLifetime->generation == generationBeforeTemporarySave + 1 &&
            patchLifetime->savedataLoadBegins == temporarySaveBeginsBefore + 1 &&
            patchLifetime->savedataLoadEnds == temporarySaveEndsBefore + 1 &&
            writeNotifications == writesBeforeTemporarySave && !patchLifetime->active &&
            savedataMutationEntryBlocked && !sameImageLifetime(&temporarySaveSample),
            "mCore loadTemporarySave invalidates attribution before SRAM remapping without a raw or bus write");
    struct ImageSample afterTemporarySave = { 0 };
    require(captureImage(patchCore, &afterTemporarySave, arguments[2]) &&
            sameImageLifetime(&afterTemporarySave) && !sameImageLifetime(&temporarySaveSample),
            "fresh sample is available after mCore loadTemporarySave completes");
    free(savedataLoadBaseline);
    free(loadedSavedata);
    free(temporarySaveBaseline);
    free(temporaryLoadedSavedata);
    free(originalSavedata);
    free(modifiedSavedata);
    free(restoredSavedata);
    struct GB* mbc3Core = (struct GB*)patchCore->board;
    patchCore->busWrite8(patchCore, 0x0000, 0x0A);
    patchCore->busWrite8(patchCore, 0x4000, 0x00);
    struct ImageSample mbc3SramSample = { 0 };
    if (!mbc3Core || mbc3Core->memory.mbcType != GB_MBC3 ||
        !mbc3Core->memory.sram || !mbc3Core->memory.sramBank ||
        !mbc3Core->memory.sramAccess || mbc3Core->memory.rtcAccess ||
        !captureImage(patchCore, &mbc3SramSample, arguments[2])) return 2;
    unsigned char originalMbc3Sram = (unsigned char)patchCore->busRead8(patchCore, 0xA000);
    unsigned char replacementMbc3Sram = originalMbc3Sram ^ 0x80;
    unsigned writesBeforeMbc3Sram = writeNotifications;
    uint64_t generationBeforeMbc3Sram = patchLifetime->generation;
    writeWitness = &mbc3SramSample;
    writeInvalidatedAtEntry = false;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    patchCore->busWrite8(patchCore, 0xA000, replacementMbc3Sram);
    unsigned char actualMbc3Sram = (unsigned char)patchCore->busRead8(patchCore, 0xA000);
    require(actualMbc3Sram == replacementMbc3Sram &&
            mbc3Core->memory.sramBank[0] == replacementMbc3Sram,
            "actual MBC3 external-RAM bus write changes selected SRAM storage");
    require(writeNotifications == writesBeforeMbc3Sram + 1 &&
            patchLifetime->generation == generationBeforeMbc3Sram + 1 &&
            writeInvalidatedAtEntry && !sameImageLifetime(&mbc3SramSample),
            "MBC3 SRAM write invalidates retained attribution through the bus observer");
    writeWitness = NULL;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    if (mbc3Core->memory.romSize < 4 * GB_SIZE_CART_BANK0) return 2;
    int originalMbc3RomBank = mbc3Core->memory.currentBank;
    int redMbc3RomBank = originalMbc3RomBank == 2 ? 3 : 2;
    int greenMbc3RomBank = redMbc3RomBank == 2 ? 3 : 2;
    struct ImageSample mbc3RomBankRedSample = { 0 };
    if (!captureImage(patchCore, &mbc3RomBankRedSample, arguments[2])) return 2;
    unsigned writesBeforeMbc3RomBank = writeNotifications;
    uint64_t generationBeforeMbc3RomBank = patchLifetime->generation;
    writeWitness = &mbc3RomBankRedSample;
    writeInvalidatedAtEntry = false;
    S10ProbeSetWriteObserver(NULL);
    patchCore->busWrite8(patchCore, 0x2000, redMbc3RomBank);
    require(mbc3Core->memory.currentBank == redMbc3RomBank &&
            mbc3Core->memory.romBank ==
                    &mbc3Core->memory.rom[redMbc3RomBank * GB_SIZE_CART_BANK0] &&
            writeNotifications == writesBeforeMbc3RomBank &&
            patchLifetime->generation == generationBeforeMbc3RomBank &&
            sameImageLifetime(&mbc3RomBankRedSample),
            "MBC3 ROM-bank register changes the mapped bank while disabled observer leaves stale attribution current");
    writeWitness = NULL;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    struct ImageSample mbc3RomBankGreenSample = { 0 };
    if (!captureImage(patchCore, &mbc3RomBankGreenSample, arguments[2])) return 2;
    writesBeforeMbc3RomBank = writeNotifications;
    generationBeforeMbc3RomBank = patchLifetime->generation;
    writeWitness = &mbc3RomBankGreenSample;
    writeInvalidatedAtEntry = false;
    patchCore->busWrite8(patchCore, 0x2000, greenMbc3RomBank);
    require(mbc3Core->memory.currentBank == greenMbc3RomBank &&
            mbc3Core->memory.romBank ==
                    &mbc3Core->memory.rom[greenMbc3RomBank * GB_SIZE_CART_BANK0] &&
            writeNotifications == writesBeforeMbc3RomBank + 1 &&
            patchLifetime->generation == generationBeforeMbc3RomBank + 1 &&
            writeInvalidatedAtEntry && !sameImageLifetime(&mbc3RomBankGreenSample),
            "MBC3 ROM-bank switch invalidates retained attribution before remapping");
    writeWitness = NULL;
    struct ImageSample videoRegisterRedSample = { 0 };
    if (!captureImage(patchCore, &videoRegisterRedSample, arguments[2])) return 2;
    unsigned char originalScrollY = (unsigned char)patchCore->busRead8(patchCore, 0xFF42);
    unsigned char redScrollY = originalScrollY ^ 0x5A;
    unsigned writesBeforeVideoRegister = writeNotifications;
    uint64_t generationBeforeVideoRegister = patchLifetime->generation;
    writeWitness = &videoRegisterRedSample;
    writeInvalidatedAtEntry = false;
    S10ProbeSetWriteObserver(NULL);
    patchCore->busWrite8(patchCore, 0xFF42, redScrollY);
    require((unsigned char)patchCore->busRead8(patchCore, 0xFF42) == redScrollY &&
            writeNotifications == writesBeforeVideoRegister &&
            patchLifetime->generation == generationBeforeVideoRegister &&
            sameImageLifetime(&videoRegisterRedSample),
            "video I/O register changes while disabled observer leaves prior sample current");
    writeWitness = NULL;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    struct ImageSample videoRegisterGreenSample = { 0 };
    if (!captureImage(patchCore, &videoRegisterGreenSample, arguments[2])) return 2;
    unsigned char greenScrollX =
            (unsigned char)patchCore->busRead8(patchCore, 0xFF43) ^ 0xA5;
    writesBeforeVideoRegister = writeNotifications;
    generationBeforeVideoRegister = patchLifetime->generation;
    writeWitness = &videoRegisterGreenSample;
    writeInvalidatedAtEntry = false;
    patchCore->busWrite8(patchCore, 0xFF43, greenScrollX);
    require((unsigned char)patchCore->busRead8(patchCore, 0xFF43) == greenScrollX &&
            writeNotifications == writesBeforeVideoRegister + 1 &&
            patchLifetime->generation == generationBeforeVideoRegister + 1 &&
            writeInvalidatedAtEntry && !sameImageLifetime(&videoRegisterGreenSample),
            "video I/O register write invalidates retained attribution before mutation");
    writeWitness = NULL;
    patchCore->busWrite8(patchCore, 0xFF40, 0x00);
    if ((unsigned char)patchCore->busRead8(patchCore, 0xFF40) != 0 ||
        mbc3Core->video.mode >= 2) return 2;
    struct ImageSample videoMemoryRedSample = { 0 };
    if (!captureImage(patchCore, &videoMemoryRedSample, arguments[2])) return 2;
    unsigned char originalVram = mbc3Core->video.vramBank[0];
    unsigned char redVram = originalVram ^ 0x39;
    writesBeforeVideoRegister = writeNotifications;
    generationBeforeVideoRegister = patchLifetime->generation;
    writeWitness = &videoMemoryRedSample;
    writeInvalidatedAtEntry = false;
    S10ProbeSetWriteObserver(NULL);
    patchCore->busWrite8(patchCore, 0x8000, redVram);
    require(mbc3Core->video.vramBank[0] == redVram &&
            (unsigned char)patchCore->busRead8(patchCore, 0x8000) == redVram &&
            writeNotifications == writesBeforeVideoRegister &&
            patchLifetime->generation == generationBeforeVideoRegister &&
            sameImageLifetime(&videoMemoryRedSample),
            "VRAM bus write changes actual video memory while disabled observer leaves stale attribution current");
    writeWitness = NULL;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    struct ImageSample videoMemoryGreenSample = { 0 };
    if (!captureImage(patchCore, &videoMemoryGreenSample, arguments[2])) return 2;
    unsigned char originalOam = mbc3Core->video.oam.raw[0];
    unsigned char greenOam = originalOam ^ 0xC3;
    writesBeforeVideoRegister = writeNotifications;
    generationBeforeVideoRegister = patchLifetime->generation;
    writeWitness = &videoMemoryGreenSample;
    writeInvalidatedAtEntry = false;
    patchCore->busWrite8(patchCore, 0xFE00, greenOam);
    require(mbc3Core->video.oam.raw[0] == greenOam &&
            (unsigned char)patchCore->busRead8(patchCore, 0xFE00) == greenOam &&
            writeNotifications == writesBeforeVideoRegister + 1 &&
            patchLifetime->generation == generationBeforeVideoRegister + 1 &&
            writeInvalidatedAtEntry && !sameImageLifetime(&videoMemoryGreenSample),
            "OAM bus write invalidates retained attribution before mutating actual video memory");
    writeWitness = NULL;
    patchCore->busWrite8(patchCore, 0xFF07, 0x04);
    if (mbc3Core->timer.timaPeriod != (1024 >> 4) ||
        ((unsigned char)patchCore->busRead8(patchCore, 0xFF07) & 0x07) != 0x04) return 2;
    struct ImageSample timerControlRedSample = { 0 };
    if (!captureImage(patchCore, &timerControlRedSample, arguments[2])) return 2;
    unsigned writesBeforeTimerControl = writeNotifications;
    uint64_t generationBeforeTimerControl = patchLifetime->generation;
    writeWitness = &timerControlRedSample;
    writeInvalidatedAtEntry = false;
    S10ProbeSetWriteObserver(NULL);
    patchCore->busWrite8(patchCore, 0xFF07, 0x05);
    require(mbc3Core->timer.timaPeriod == (16 >> 4) &&
            ((unsigned char)patchCore->busRead8(patchCore, 0xFF07) & 0x07) == 0x05 &&
            writeNotifications == writesBeforeTimerControl &&
            patchLifetime->generation == generationBeforeTimerControl &&
            sameImageLifetime(&timerControlRedSample),
            "timer TAC write changes actual timer period while disabled observer leaves stale attribution current");
    writeWitness = NULL;
    S10ProbeSetWriteObserver(observeUnifiedWrite);
    struct ImageSample timerControlGreenSample = { 0 };
    if (!captureImage(patchCore, &timerControlGreenSample, arguments[2])) return 2;
    writesBeforeTimerControl = writeNotifications;
    generationBeforeTimerControl = patchLifetime->generation;
    writeWitness = &timerControlGreenSample;
    writeInvalidatedAtEntry = false;
    patchCore->busWrite8(patchCore, 0xFF07, 0x06);
    require(mbc3Core->timer.timaPeriod == (64 >> 4) &&
            ((unsigned char)patchCore->busRead8(patchCore, 0xFF07) & 0x07) == 0x06 &&
            writeNotifications == writesBeforeTimerControl + 1 &&
            patchLifetime->generation == generationBeforeTimerControl + 1 &&
            writeInvalidatedAtEntry && !sameImageLifetime(&timerControlGreenSample),
            "timer TAC bus write invalidates retained attribution before changing actual timer period");
    writeWitness = NULL;
    struct ImageSample directCpuFieldSample = { 0 };
    if (!captureImage(patchCore, &directCpuFieldSample, arguments[2])) return 2;
    struct SM83Core* directCpu = (struct SM83Core*)patchCore->cpu;
    unsigned char originalAccumulator = directCpu->a;
    unsigned writesBeforeDirectCpuField = writeNotifications;
    uint64_t generationBeforeDirectCpuField = patchLifetime->generation;
    directCpu->a ^= 0x80;
    if (directCpu->a == originalAccumulator ||
        writeNotifications != writesBeforeDirectCpuField ||
        patchLifetime->generation != generationBeforeDirectCpuField ||
        !sameImageLifetime(&directCpuFieldSample)) return 2;
    printf("LIMIT: direct internal SM83Core.a mutation bypasses mCore observers and leaves its sample current\n");
    struct ImageSample directWramSample = { 0 };
    if (!captureImage(patchCore, &directWramSample, arguments[2])) return 2;
    struct GB* directBoard = (struct GB*)patchCore->board;
    if (!directBoard || !directBoard->memory.wramBank) return 2;
    unsigned char originalWram = directBoard->memory.wramBank[0x356];
    unsigned char sampledWram = (unsigned char)patchCore->busRead8(patchCore, 0xD356);
    unsigned writesBeforeDirectWram = writeNotifications;
    uint64_t generationBeforeDirectWram = patchLifetime->generation;
    if (originalWram != sampledWram || directWramSample.capture.ram[0] != sampledWram) return 2;
    directBoard->memory.wramBank[0x356] ^= 0x80;
    unsigned char changedWram = (unsigned char)patchCore->busRead8(patchCore, 0xD356);
    if (changedWram == originalWram ||
        directWramSample.capture.ram[0] == changedWram ||
        writeNotifications != writesBeforeDirectWram ||
        patchLifetime->generation != generationBeforeDirectWram ||
        !sameImageLifetime(&directWramSample)) return 2;
    printf("LIMIT: direct internal GB WRAM mutation bypasses mCore observers and leaves its stale RAM sample current\n");
    struct ImageSample beforeThreadAdoption = { 0 };
    if (!captureImage(patchCore, &beforeThreadAdoption, arguments[2])) return 2;
    struct ThreadPublicationProbe threadProbe = {
        .romPath = arguments[1],
        .romHash = arguments[2],
        .owner = patchCore,
        .prior = &beforeThreadAdoption
    };
    struct mCoreThread threadContext = { 0 };
    threadContext.core = patchCore;
    threadContext.userData = &threadProbe;
    bool threadStarted = mCoreThreadStart(&threadContext);
    bool threadPaused = false;
    if (threadStarted) {
        mCoreThreadPause(&threadContext);
        threadPaused = mCoreThreadIsPaused(&threadContext);
        mCoreThreadRunFunction(&threadContext, captureOnOwnerThread);
        mCoreThreadEnd(&threadContext);
        mCoreThreadJoin(&threadContext);
    }
    require(threadStarted && threadPaused && threadProbe.ranOnOwnerThread &&
                    threadProbe.priorInvalidated,
            "mCoreThread adopts the existing core and invalidates its prior sample on the owner thread");
    require(threadProbe.loaded && threadProbe.captured && threadProbe.sampleCurrent,
            "mCoreThreadRunFunction captures and publishes a fresh current sample across its synchronized handoff");
    destroyCore(patchCore);
    struct mCore* oversizedSavedataCore = createInitializedCore();
    if (!oversizedSavedataCore || !loadReference(oversizedSavedataCore, arguments[1])) return 2;
    struct GB* oversizedSavedataBoard = oversizedSavedataCore->board;
    struct Lifetime* oversizedSavedataLifetime =
            findLifetime((uintptr_t)oversizedSavedataCore);
    bool oversizedSavedataMemoryOnly = oversizedSavedataBoard &&
            !oversizedSavedataBoard->sramVf && oversizedSavedataBoard->memory.sram &&
            oversizedSavedataLifetime;
    require(oversizedSavedataMemoryOnly,
            "oversized savedata fixture has memory-only SRAM and an attached lifetime");
    if (!oversizedSavedataMemoryOnly) {
        destroyCore(oversizedSavedataCore);
        return 2;
    }
    const size_t oversizedSavedataInputSize = 0x20001;
    unsigned char* oversizedSavedataInput = malloc(oversizedSavedataInputSize);
    if (!oversizedSavedataInput) {
        destroyCore(oversizedSavedataCore);
        return 2;
    }
    memset(oversizedSavedataInput, 0xA5, oversizedSavedataInputSize);
    oversizedSavedataInput[oversizedSavedataInputSize - 1] = 0x3C;
    struct ImageSample oversizedSavedataRedSample = { 0 };
    if (!captureImage(oversizedSavedataCore, &oversizedSavedataRedSample, arguments[2])) return 2;
    unsigned char oversizedSavedataRedByteBefore = oversizedSavedataBoard->memory.sram[0];
    uint64_t oversizedSavedataRedGeneration = oversizedSavedataLifetime->generation;
    unsigned oversizedSavedataRedBegins = oversizedSavedataLifetime->savedataRestoreBegins;
    unsigned oversizedSavedataRedEnds = oversizedSavedataLifetime->savedataRestoreEnds;
    unsigned oversizedSavedataRedWrites = writeNotifications;
    S10ProbeSetLifetimeObserver(NULL);
    bool oversizedSavedataRedRestored = oversizedSavedataCore->savedataRestore(
            oversizedSavedataCore, oversizedSavedataInput, oversizedSavedataInputSize, true);
    void* oversizedSavedataRedClone = NULL;
    size_t oversizedSavedataRedCloneSize = oversizedSavedataCore->savedataClone(
            oversizedSavedataCore, &oversizedSavedataRedClone);
    bool oversizedSavedataRedChanged = oversizedSavedataRedRestored &&
            oversizedSavedataRedCloneSize == 0x20000 && oversizedSavedataRedClone &&
            ((unsigned char*)oversizedSavedataRedClone)[0] == 0xA5 &&
            ((unsigned char*)oversizedSavedataRedClone)[0x1FFFF] == 0xA5 &&
            oversizedSavedataBoard->memory.sram[0] != oversizedSavedataRedByteBefore &&
            sameImageLifetime(&oversizedSavedataRedSample) &&
            oversizedSavedataLifetime->generation == oversizedSavedataRedGeneration &&
            oversizedSavedataLifetime->savedataRestoreBegins == oversizedSavedataRedBegins &&
            oversizedSavedataLifetime->savedataRestoreEnds == oversizedSavedataRedEnds &&
            writeNotifications == oversizedSavedataRedWrites;
    require(oversizedSavedataRedChanged,
            "oversized memory-only restore clamps SRAM to 128 KiB while disabled observation leaves stale attribution current");
    free(oversizedSavedataRedClone);
    struct ImageSample oversizedSavedataGreenSample = { 0 };
    if (!captureImage(oversizedSavedataCore, &oversizedSavedataGreenSample, arguments[2])) return 2;
    memset(oversizedSavedataInput, 0x5A, oversizedSavedataInputSize);
    oversizedSavedataInput[oversizedSavedataInputSize - 1] = 0xC3;
    unsigned oversizedSavedataGreenBegins = oversizedSavedataLifetime->savedataRestoreBegins;
    unsigned oversizedSavedataGreenEnds = oversizedSavedataLifetime->savedataRestoreEnds;
    uint64_t oversizedSavedataGreenGeneration = oversizedSavedataLifetime->generation;
    unsigned oversizedSavedataGreenWrites = writeNotifications;
    savedataMutationWitness = &oversizedSavedataGreenSample;
    savedataMutationEntryBlocked = false;
    S10ProbeSetLifetimeObserver(observeUnifiedLifetime);
    bool oversizedSavedataGreenRestored = oversizedSavedataCore->savedataRestore(
            oversizedSavedataCore, oversizedSavedataInput, oversizedSavedataInputSize, true);
    savedataMutationWitness = NULL;
    void* oversizedSavedataGreenClone = NULL;
    size_t oversizedSavedataGreenCloneSize = oversizedSavedataCore->savedataClone(
            oversizedSavedataCore, &oversizedSavedataGreenClone);
    bool oversizedSavedataGreenChanged = oversizedSavedataGreenRestored &&
            oversizedSavedataGreenCloneSize == 0x20000 && oversizedSavedataGreenClone &&
            ((unsigned char*)oversizedSavedataGreenClone)[0] == 0x5A &&
            ((unsigned char*)oversizedSavedataGreenClone)[0x1FFFF] == 0x5A;
    require(oversizedSavedataGreenChanged,
            "observed oversized memory-only restore copies only the clamped 128 KiB");
    require(oversizedSavedataLifetime->generation == oversizedSavedataGreenGeneration + 1 &&
            oversizedSavedataLifetime->savedataRestoreBegins == oversizedSavedataGreenBegins + 1 &&
            oversizedSavedataLifetime->savedataRestoreEnds == oversizedSavedataGreenEnds + 1 &&
            writeNotifications == oversizedSavedataGreenWrites && !oversizedSavedataLifetime->active &&
            savedataMutationEntryBlocked && !sameImageLifetime(&oversizedSavedataGreenSample),
            "oversized restore invalidates attribution before the clamped write without raw or bus notifications");
    struct ImageSample afterOversizedSavedataRestore = { 0 };
    require(captureImage(oversizedSavedataCore, &afterOversizedSavedataRestore, arguments[2]) &&
            sameImageLifetime(&afterOversizedSavedataRestore) &&
            !sameImageLifetime(&oversizedSavedataGreenSample),
            "fresh sample is available after oversized memory-only restore completes");
    free(oversizedSavedataGreenClone);
    free(oversizedSavedataInput);
    destroyCore(oversizedSavedataCore);
    free(savedataLoadBuffer);
    free(temporarySaveBuffer);
    destroyCore(coreB);
    free(state);
    S10ProbeSetLifetimeObserver(NULL);
    S10ProbeSetResetObserver(NULL);
    S10ProbeSetStateLoadObserver(NULL);
    S10ProbeSetNamedLoadObserver(NULL);
        S10ProbeSetWriteObserver(NULL);
        S10ProbeSetWramAliasObserver(NULL);
        S10ProbeSetRomAliasObserver(NULL);
        S10ProbeSetMemoryAliasObserver(NULL);
        S10ProbeSetExecutionObserver(NULL);
        S10ProbeSetCpuExecutionObserver(NULL);
    require(!lifetimes[0].owner && !lifetimes[1].owner,
            "actual deinit cleans all unified automatic owner bindings");

        struct mCore* evidenceCore = createInitializedCore();
        bool evidenceReady = evidenceCore && evidenceCore->captureProgressEvidence &&
                loadReference(evidenceCore, arguments[1]);
        struct ProductionEvidenceProbe evidenceProbe = { .romHash = arguments[2] };
        struct mCoreThread evidenceThread = { 0 };
        evidenceThread.core = evidenceCore;
        evidenceThread.userData = &evidenceProbe;
        bool evidenceThreadStarted = evidenceReady && mCoreThreadStart(&evidenceThread);
        printf("OBSERVE: production evidence core ready=%d thread_started=%d\n",
                evidenceReady, evidenceThreadStarted);
        fflush(stdout);
        bool evidenceThreadPaused = false;
        bool offOwnerCaptureRejected = false;
        bool foreignMutationRejected = false;
        if (evidenceThreadStarted) {
            mCoreThreadPause(&evidenceThread);
            evidenceThreadPaused = mCoreThreadIsPaused(&evidenceThread);
            printf("OBSERVE: production evidence worker paused=%d\n", evidenceThreadPaused);
            fflush(stdout);
            mCoreThreadRunFunction(&evidenceThread, captureProductionEvidence);
            printf("OBSERVE: production evidence owner callback returned\n");
            fflush(stdout);

            struct mCoreProgressEvidence offOwnerEvidence;
            memset(&offOwnerEvidence, 0xA5, sizeof(offOwnerEvidence));
            const char* offOwnerReason = NULL;
            enum mCoreProgressEvidenceStatus offOwnerStatus =
                    evidenceCore->captureProgressEvidence(evidenceCore,
                            "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                            5000, &offOwnerEvidence, &offOwnerReason);
            struct mCoreProgressEvidence emptyEvidence = { 0 };
            offOwnerCaptureRejected = offOwnerStatus == mCORE_PROGRESS_EVIDENCE_UNAVAILABLE &&
                    offOwnerReason && strcmp(offOwnerReason, "owner_thread_unavailable") == 0 &&
                    memcmp(&offOwnerEvidence, &emptyEvidence, sizeof(emptyEvidence)) == 0;
            printf("OBSERVE: production off-owner capture status=%d reason=%s\n",
                    offOwnerStatus, offOwnerReason ? offOwnerReason : "none");
            fflush(stdout);

            if (evidenceProbe.sampleMatches) {
                evidenceCore->busWrite8(evidenceCore, 0xD356,
                        (uint8_t)evidenceCore->busRead8(evidenceCore, 0xD356) ^ 0x02);
                struct mCoreProgressEvidence foreignEvidence;
                memset(&foreignEvidence, 0xA5, sizeof(foreignEvidence));
                const char* foreignReason = NULL;
                enum mCoreProgressEvidenceStatus foreignStatus =
                        evidenceCore->captureProgressEvidence(evidenceCore,
                                "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1",
                                5000, &foreignEvidence, &foreignReason);
                foreignMutationRejected = foreignStatus == mCORE_PROGRESS_EVIDENCE_UNSUPPORTED &&
                        foreignReason && strcmp(foreignReason, "lifecycle_unverified") == 0 &&
                        memcmp(&foreignEvidence, &emptyEvidence, sizeof(emptyEvidence)) == 0;
                printf("OBSERVE: production off-owner mutation capture status=%d reason=%s\n",
                        foreignStatus, foreignReason ? foreignReason : "none");
                fflush(stdout);
            }
            mCoreThreadEnd(&evidenceThread);
            mCoreThreadJoin(&evidenceThread);
            printf("OBSERVE: production evidence worker joined\n");
            fflush(stdout);
        }
        require(evidenceThreadStarted && evidenceThreadPaused && evidenceProbe.ranOnOwnerThread,
                "production sampler executes only on its initialized core's owner thread");
        require(evidenceProbe.defaultUnsupported,
                "production sampler defaults to unsupported when lifecycle coverage is unverified");
        require(evidenceProbe.sampleMatches,
                "production core capture hashes the actual active ROM and reads the approved RAM facts");
        require(evidenceProbe.invalidInputsFailClosed && evidenceProbe.mutationAdvances,
                "production capture rejects unsupported inputs and tracks valid mutation generation and sequence");
        require(evidenceProbe.resetEntryRefused && evidenceProbe.resetExitRefused &&
                evidenceProbe.resetEntries == 2 && evidenceProbe.resetExits == 2,
                "production capture refuses throughout nested owner-thread resets");
        require(evidenceProbe.resetRecovery,
                "production capture resumes after reset without consuming refused sequences");
        require(evidenceProbe.stateLoadRefused && evidenceProbe.rejectedStateLoadRefused,
                "production capture refuses during successful and rejected native State load");
        require(evidenceProbe.stateLoadRecovery,
                "production capture resumes after State loads without consuming refused sequences");
        require(offOwnerCaptureRejected,
                "production core rejects off-owner capture without publishing partial evidence");
        require(foreignMutationRejected,
                "production core makes off-owner mutation sticky unsupported");
        destroyCore(evidenceCore);
        require(!findLifetime((uintptr_t)evidenceCore),
                "production evidence core releases its owner state during deinit");

        struct mCore* generationCore = createInitializedCore();
        bool generationReady = generationCore && generationCore->captureProgressEvidence &&
                loadReference(generationCore, arguments[1]);
        struct GenerationExhaustionProbe generationProbe = { 0 };
        struct mCoreThread generationThread = { 0 };
        generationThread.core = generationCore;
        generationThread.userData = &generationProbe;
        bool generationThreadStarted = generationReady && mCoreThreadStart(&generationThread);
        bool generationThreadPaused = false;
        if (generationThreadStarted) {
                mCoreThreadPause(&generationThread);
                generationThreadPaused = mCoreThreadIsPaused(&generationThread);
                mCoreThreadRunFunction(&generationThread, captureGenerationExhaustion);
                mCoreThreadEnd(&generationThread);
                mCoreThreadJoin(&generationThread);
        }
        require(generationThreadStarted && generationThreadPaused && generationProbe.initialCapture &&
                generationProbe.reasonPreserved,
                "production sampler preserves the generation-exhausted refusal reason after owner-thread capture");
        if (generationCore) destroyCore(generationCore);

        struct mCore* namedCore = createInitializedCore();
        bool namedReady = namedCore && namedCore->captureProgressEvidence &&
                loadReference(namedCore, arguments[1]);
        struct NamedEvidenceProbe namedProbe = { 0 };
        struct mCoreThread namedThread = { 0 };
        namedThread.core = namedCore;
        namedThread.userData = &namedProbe;
        bool namedThreadStarted = namedReady && mCoreThreadStart(&namedThread);
        bool namedThreadPaused = false;
        if (namedThreadStarted) {
                mCoreThreadPause(&namedThread);
                namedThreadPaused = mCoreThreadIsPaused(&namedThread);
                mCoreThreadRunFunction(&namedThread, captureNamedLoadEvidence);
                mCoreThreadEnd(&namedThread);
                mCoreThreadJoin(&namedThread);
        }
        require(namedThreadStarted && namedThreadPaused && namedProbe.initialCapture && namedProbe.rejected &&
                namedProbe.entryRefused && namedProbe.exitRefused && namedProbe.remainsUnsupported &&
                namedProbe.resetDoesNotReauthorize && namedProbe.successfulLoad &&
                namedProbe.successfulLoadUnsupported,
                "production evidence stays unsupported across rejected and successful named State loads and reset");
        if (namedCore) destroyCore(namedCore);

        struct mCore* yankCore = createInitializedCore();
        bool yankReady = yankCore && yankCore->captureProgressEvidence &&
                loadReference(yankCore, arguments[1]);
        struct YankEvidenceProbe yankProbe = { 0 };
        struct mCoreThread yankThread = { 0 };
        yankThread.core = yankCore;
        yankThread.userData = &yankProbe;
        bool yankThreadStarted = yankReady && mCoreThreadStart(&yankThread);
        bool yankThreadPaused = false;
        if (yankThreadStarted) {
                mCoreThreadPause(&yankThread);
                yankThreadPaused = mCoreThreadIsPaused(&yankThread);
                mCoreThreadRunFunction(&yankThread, captureYankEvidence);
                mCoreThreadEnd(&yankThread);
                mCoreThreadJoin(&yankThread);
        }
        require(yankThreadStarted && yankThreadPaused && yankProbe.initialCapture && yankProbe.yanked &&
                yankProbe.yankUnsupported && yankProbe.resetUnsupported,
                "production evidence stays unsupported after direct cartridge yank and reset");
        if (yankCore) destroyCore(yankCore);

        struct mCore* reloadCore = createInitializedCore();
        bool reloadReady = reloadCore && reloadCore->captureProgressEvidence &&
                loadReference(reloadCore, arguments[1]);
        struct DirectReloadEvidenceProbe reloadProbe = { .romPath = arguments[1] };
        struct mCoreThread reloadThread = { 0 };
        reloadThread.core = reloadCore;
        reloadThread.userData = &reloadProbe;
        bool reloadThreadStarted = reloadReady && mCoreThreadStart(&reloadThread);
        bool reloadThreadPaused = false;
        if (reloadThreadStarted) {
                mCoreThreadPause(&reloadThread);
                reloadThreadPaused = mCoreThreadIsPaused(&reloadThread);
                mCoreThreadRunFunction(&reloadThread, captureDirectReloadEvidence);
                mCoreThreadEnd(&reloadThread);
                mCoreThreadJoin(&reloadThread);
        }
        require(reloadThreadStarted && reloadThreadPaused && reloadProbe.initialCapture &&
                reloadProbe.unloaded && reloadProbe.reloaded && reloadProbe.remainsUnsupported,
                "production evidence stays unsupported after direct ROM unload and reload");
        if (reloadCore) destroyCore(reloadCore);

        struct mCore* failClosedCore = createInitializedCore();
        bool failClosedReady = failClosedCore && failClosedCore->captureProgressEvidence &&
                loadReference(failClosedCore, arguments[1]);
        struct ProductionFailClosedProbe failClosedProbe = { .romPath = arguments[1] };
        struct mCoreThread failClosedThread = { 0 };
        failClosedThread.core = failClosedCore;
        failClosedThread.userData = &failClosedProbe;
        bool failClosedStarted = failClosedReady && mCoreThreadStart(&failClosedThread);
        bool failClosedPaused = false;
        if (failClosedStarted) {
                mCoreThreadPause(&failClosedThread);
                failClosedPaused = mCoreThreadIsPaused(&failClosedThread);
                mCoreThreadRunFunction(&failClosedThread, verifyProductionFailClosedLifecycle);
                mCoreThreadEnd(&failClosedThread);
                mCoreThreadJoin(&failClosedThread);
        }
        require(failClosedStarted && failClosedPaused && failClosedProbe.defaultUnsupported &&
                failClosedProbe.directMutationUnsupported && failClosedProbe.resetUnsupported &&
                failClosedProbe.nativeStateLoadsUnsupported && failClosedProbe.namedStateLoadsUnsupported &&
                failClosedProbe.rewindUnsupported && failClosedProbe.unloadReloadUnsupported &&
                failClosedProbe.yankResetUnsupported && failClosedProbe.operationsSucceeded,
                "production evidence remains fail-closed across direct mutation, reset, State load, rewind, unload/reload and yank");
        if (failClosedCore) destroyCore(failClosedCore);

        struct mCore* contendedCore = createInitializedCore();
        bool contendedReady = contendedCore && contendedCore->captureProgressEvidence &&
                loadReference(contendedCore, arguments[1]);
        struct ContendedCaptureProbe contendedProbe = { 0 };
        struct mCoreThread contendedThread = { 0 };
        contendedThread.core = contendedCore;
        contendedThread.userData = &contendedProbe;
        bool contendedStarted = contendedReady && mCoreThreadStart(&contendedThread);
        bool contendedPaused = false;
        if (contendedStarted) {
                mCoreThreadPause(&contendedThread);
                contendedPaused = mCoreThreadIsPaused(&contendedThread);
                mCoreThreadRunFunction(&contendedThread, captureContendedEvidence);
                mCoreThreadEnd(&contendedThread);
                mCoreThreadJoin(&contendedThread);
        }
        require(contendedStarted && contendedPaused && contendedProbe.refusedWhileHeld &&
                contendedProbe.recovered,
                "production capture refuses a held evidence mutex without consuming sequence");
        if (contendedCore) destroyCore(contendedCore);

        struct mCore* reentrantCore = createInitializedCore();
        bool reentrantReady = reentrantCore && reentrantCore->captureProgressEvidence &&
                loadReference(reentrantCore, arguments[1]);
        struct ReentrantCaptureProbe reentrantProbe = { 0 };
        struct mCoreThread reentrantThread = { 0 };
        reentrantThread.core = reentrantCore;
        reentrantThread.userData = &reentrantProbe;
        bool reentrantStarted = reentrantReady && mCoreThreadStart(&reentrantThread);
        bool reentrantPaused = false;
        if (reentrantStarted) {
                mCoreThreadPause(&reentrantThread);
                reentrantPaused = mCoreThreadIsPaused(&reentrantThread);
                mCoreThreadRunFunction(&reentrantThread, captureReentrantEvidence);
                mCoreThreadEnd(&reentrantThread);
                mCoreThreadJoin(&reentrantThread);
        }
        require(reentrantStarted && reentrantPaused && reentrantProbe.invoked &&
                reentrantProbe.refused && reentrantProbe.ordered,
                "reentrant capture is refused without duplicating or consuming sequence");
        if (reentrantCore) destroyCore(reentrantCore);

        struct mCore* mutationCore = createInitializedCore();
        bool mutationReady = mutationCore && mutationCore->captureProgressEvidence &&
                loadReference(mutationCore, arguments[1]);
        struct NestedMutationProbe mutationProbe = { 0 };
        struct mCoreThread mutationThread = { 0 };
        mutationThread.core = mutationCore;
        mutationThread.userData = &mutationProbe;
        bool mutationStarted = mutationReady && mCoreThreadStart(&mutationThread);
        bool mutationPaused = false;
        if (mutationStarted) {
                mCoreThreadPause(&mutationThread);
                mutationPaused = mCoreThreadIsPaused(&mutationThread);
                mCoreThreadRunFunction(&mutationThread, captureDuringNestedMutation);
                mCoreThreadEnd(&mutationThread);
                mCoreThreadJoin(&mutationThread);
        }
        require(mutationStarted && mutationPaused && mutationProbe.invoked &&
                mutationProbe.refused && mutationProbe.recovered,
                "nested observed RAM mutation refuses capture without consuming sequence");
        if (mutationCore) destroyCore(mutationCore);

        printf("PASS: one hundred fifty-seven unified checks including reentrant and contended capture refusal, direct cartridge reload and yank, default lifecycle refusal across unobservable direct mutation and known lifecycle operations, production named-load refusal, reset and native State-load refusal, owner-thread evidence capture and mutation rejection, generation-exhaustion reason preservation, direct board resets, video/timer registers and memory, ROM patches, cheats, MBC3 SRAM/ROM-bank switching, owner-thread adoption, oversized memory-only, memory-only and file-backed save restoration, save loading and temporary-save mapping plus eleven CNG fixtures\n");
    printf("LIMIT: fixture raw-sample attribution; no thread lock, complete mutation set, guest semantics or production eligibility\n");
    printf("LIMIT: serialized native owner-thread handoff only; concurrent observer/capture races and Lua/.NET publication remain unverified\n");
    return 0;
}