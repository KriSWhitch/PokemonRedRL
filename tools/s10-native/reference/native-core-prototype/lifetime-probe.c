#define main fixture_probe_entry
#include "capture-probe.c"
#undef main
#include <fcntl.h>
#include <mgba/core/core.h>
#include <mgba/core/config.h>
#include <mgba/gb/core.h>
#include <mgba-util/vfs.h>
#include "lifetime-observer.h"

struct Lifetime {
    struct mCore* owner;
    uint64_t attachment;
    uint64_t generation;
    unsigned attempts;
    unsigned completions;
    unsigned resets;
    unsigned nativeLoads;
    unsigned savedataRestoreBegins;
    unsigned savedataRestoreEnds;
    unsigned savedataRestoreDepth;
    unsigned savedataLoadBegins;
    unsigned savedataLoadEnds;
    unsigned savedataLoadDepth;
    unsigned namedBegins;
    unsigned namedEnds;
    unsigned namedDepth;
    unsigned executionDepth;
    unsigned char ramBeforeMutation;
    bool namedSuccess;
    bool savedataRestoreOwnsBarrier;
    bool savedataLoadOwnsBarrier;
    bool ramInitialized;
    bool wramAliasExposed;
    bool romAliasExposed;
    bool memoryAliasExposed;
    bool imageReady;
    bool active;
    bool exhausted;
    bool lastSuccess;
};
struct ImageSample {
    uintptr_t ownerKey;
    uint64_t attachment;
    struct Capture capture;
};
static struct Lifetime lifetimes[2];
static uint64_t nextAttachment = 1;
static unsigned overCapacity;
static const struct ImageSample* boundaryWitness;
static size_t boundaryImageLength;
static bool boundaryInvalidated;

static struct Lifetime* findLifetime(uintptr_t key) {
    for (size_t index = 0; index < 2; ++index)
        if (lifetimes[index].owner && (uintptr_t)lifetimes[index].owner == key)
            return &lifetimes[index];
    return NULL;
}

static bool sameImageLifetime(const struct ImageSample* sample) {
    struct Lifetime* lifetime = findLifetime(sample->ownerKey);
    return lifetime && lifetime->attachment == sample->attachment &&
           lifetime->generation == sample->capture.generation &&
           lifetime->imageReady && !lifetime->active && !lifetime->namedDepth &&
           !lifetime->exhausted && !lifetime->wramAliasExposed &&
           !lifetime->romAliasExposed && !lifetime->memoryAliasExposed && !lifetime->executionDepth;
}

static void advanceSampleEpoch(struct Lifetime* lifetime) {
    if (lifetime->generation == UINT64_MAX) lifetime->exhausted = true;
    else ++lifetime->generation;
}

static void advanceLifetime(struct Lifetime* lifetime) {
    lifetime->imageReady = false;
    lifetime->ramInitialized = false;
    advanceSampleEpoch(lifetime);
}

static void observeLifetime(struct mCore* core, enum S10LifetimeEvent event, bool success) {
    struct Lifetime* lifetime = findLifetime((uintptr_t)core);
    if (event == S10_CORE_INIT) {
        if (!success || lifetime) return;
        for (size_t index = 0; index < 2; ++index) {
            if (lifetimes[index].owner) continue;
            if (nextAttachment == UINT64_MAX) break;
            lifetimes[index].owner = core;
            lifetimes[index].attachment = nextAttachment++;
            lifetimes[index].generation = 1;
            return;
        }
        ++overCapacity;
        return;
    }
    if (!lifetime) return;
    if (event == S10_SAVEDATA_LOAD_BEGIN) {
        ++lifetime->savedataLoadBegins;
        if (lifetime->savedataLoadDepth++ == 0) {
            lifetime->savedataLoadOwnsBarrier = !lifetime->active &&
                !lifetime->namedDepth && !lifetime->executionDepth;
            if (lifetime->savedataLoadOwnsBarrier) {
                advanceSampleEpoch(lifetime);
                lifetime->active = true;
            }
        }
        return;
    }
    if (event == S10_SAVEDATA_LOAD_END) {
        if (!lifetime->savedataLoadDepth) {
            require(false, "savedata load end has a matching begin");
            return;
        }
        --lifetime->savedataLoadDepth;
        ++lifetime->savedataLoadEnds;
        if (!lifetime->savedataLoadDepth) {
            if (lifetime->savedataLoadOwnsBarrier) {
                if (!lifetime->active) require(false, "savedata load owns an active barrier");
                lifetime->active = false;
            }
            lifetime->savedataLoadOwnsBarrier = false;
        }
        return;
    }
    if (event == S10_IMAGE_PATCH_BEGIN) {
        if (lifetime->active) {
            require(false, "patch begin has no active image operation");
            return;
        }
        advanceLifetime(lifetime);
        lifetime->active = true;
        return;
    }
    if (event == S10_IMAGE_PATCH_END) {
        if (!lifetime->active) {
            require(false, "patch end has a matching begin");
            return;
        }
        lifetime->active = false;
        return;
    }
    if (event == S10_SAVEDATA_RESTORE_BEGIN) {
        ++lifetime->savedataRestoreBegins;
        if (lifetime->savedataRestoreDepth++ == 0) {
            lifetime->savedataRestoreOwnsBarrier = !lifetime->active &&
                !lifetime->namedDepth && !lifetime->executionDepth;
            if (lifetime->savedataRestoreOwnsBarrier) {
                advanceSampleEpoch(lifetime);
                lifetime->active = true;
            }
        }
        return;
    }
    if (event == S10_SAVEDATA_RESTORE_END) {
        if (!lifetime->savedataRestoreDepth) {
            require(false, "savedata restore end has a matching begin");
            return;
        }
        --lifetime->savedataRestoreDepth;
        ++lifetime->savedataRestoreEnds;
        if (!lifetime->savedataRestoreDepth) {
            if (lifetime->savedataRestoreOwnsBarrier) {
                if (!lifetime->active) require(false, "savedata restore owns an active barrier");
                lifetime->active = false;
            }
            lifetime->savedataRestoreOwnsBarrier = false;
        }
        return;
    }
    if (event == S10_IMAGE_LOAD_END) {
        if (!lifetime->active) require(false, "image load exit has an active entry");
        ++lifetime->completions;
        lifetime->active = false;
        lifetime->imageReady = success;
        lifetime->lastSuccess = success;
        return;
    }
    boundaryImageLength = S10ProbeCopyRom(core, NULL, 0);
    if (event == S10_CORE_DEINIT) {
        memset(lifetime, 0, sizeof(*lifetime));
    } else {
        advanceLifetime(lifetime);
        if (event == S10_IMAGE_LOAD_BEGIN) {
            ++lifetime->attempts;
            lifetime->active = true;
        }
    }
    if (boundaryWitness && boundaryWitness->ownerKey == (uintptr_t)core)
        boundaryInvalidated = !sameImageLifetime(boundaryWitness);
}

static bool captureImage(struct mCore* core, struct ImageSample* result, const char* hash) {
    struct Lifetime* lifetime = findLifetime((uintptr_t)core);
    if (!lifetime || !lifetime->imageReady || lifetime->active ||
        lifetime->namedDepth || lifetime->exhausted || lifetime->wramAliasExposed ||
        lifetime->romAliasExposed || lifetime->memoryAliasExposed || lifetime->executionDepth)
        return false;
#ifdef S10_LIFETIME_LIBRARY
    if (!lifetime->ramInitialized) return false;
#endif
    struct Source source;
    memset(&source, 0, sizeof(source));
    source.length = S10ProbeCopyRom(core, NULL, 0);
    if (source.length != IMAGE_SIZE) return false;
    source.image = malloc(source.length);
    if (!source.image) return false;
    if (S10ProbeCopyRom(core, source.image, source.length) != source.length) {
        free(source.image);
        return false;
    }
    if (lifetime->ramInitialized)
        source.ram[0] = (unsigned char)core->busRead8(core, 0xD356);
    source.generation = lifetime->generation;
    source.lifecycleSupported = true;
    struct Control control = { 0, 5000, false };
    result->ownerKey = (uintptr_t)core;
    result->attachment = lifetime->attachment;
    bool captured = capture(&source, &control, &result->capture, NULL) == CAPTURED &&
           matchesHex(result->capture.digest, hash) && sameImageLifetime(result);
    free(source.image);
    return captured;
}

static struct mCore* createInitializedCore(void) {
    struct mCore* core = GBCoreCreate();
    if (!core || !core->init(core)) return NULL;
    mCoreInitConfig(core, NULL);
    return core;
}

static bool loadReference(struct mCore* core, const char* path) {
    struct VFile* rom = VFileOpen(path, O_RDONLY);
    if (!rom || !core->loadROM(core, rom)) return false;
    core->reset(core);
    struct Lifetime* lifetime = findLifetime((uintptr_t)core);
    if (lifetime) lifetime->ramInitialized = true;
    return true;
}

static void* rejectMap(struct VFile* file, size_t size, int flags) {
    (void)file;
    (void)size;
    (void)flags;
    return NULL;
}

static void destroyCore(struct mCore* core) {
    mCoreConfigDeinit(&core->config);
    core->deinit(core);
}

#ifndef S10_LIFETIME_LIBRARY
int main(int argumentCount, char** arguments) {
    if (fixture_probe_entry(argumentCount, arguments)) return 1;
    S10ProbeSetLifetimeObserver(observeLifetime);
    struct mCore* coreA = createInitializedCore();
    struct mCore* coreB = createInitializedCore();
    if (!coreA || !coreB) return 2;
    struct Lifetime* lifetimeA = findLifetime((uintptr_t)coreA);
    struct Lifetime* lifetimeB = findLifetime((uintptr_t)coreB);
    struct ImageSample sampleA = { 0 }, sampleB = { 0 };
    require(lifetimeA && lifetimeB && lifetimeA->attachment != lifetimeB->attachment &&
            lifetimeA->generation == 1 && lifetimeB->generation == 1 &&
            !captureImage(coreA, &sampleA, arguments[2]),
            "actual core init automatically binds distinct owners without authorizing missing ROM");

    require(loadReference(coreA, arguments[1]) && lifetimeA->generation == 2 &&
            lifetimeA->attempts == 1 && lifetimeA->completions == 1 &&
            !lifetimeA->active && captureImage(coreA, &sampleA, arguments[2]) &&
            lifetimeB->generation == 1 && !lifetimeB->imageReady,
            "actual image load attaches captured content to its owning core generation");
    require(loadReference(coreB, arguments[1]) && captureImage(coreB, &sampleB, arguments[2]) &&
            lifetimeB->generation == 2 && sameImageLifetime(&sampleA),
            "second core image load does not invalidate the first core");

    struct mCore* overflowCore = createInitializedCore();
    if (!overflowCore) return 2;
    require(overCapacity == 1 && !findLifetime((uintptr_t)overflowCore) &&
            !captureImage(overflowCore, &sampleB, arguments[2]) &&
            sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "bounded automatic registry refuses excess owner without evicting active cores");
    destroyCore(overflowCore);

    boundaryWitness = &sampleA;
    boundaryInvalidated = false;
    bool loaded = coreA->loadROM(coreA, NULL);
    size_t imageLength = 0;
    const void* image = coreA->getMemoryBlock(coreA, 0, &imageLength);
    require(!loaded && image && imageLength == IMAGE_SIZE && boundaryInvalidated &&
            boundaryImageLength == IMAGE_SIZE && lifetimeA->generation == 3 &&
            !lifetimeA->active && !lifetimeA->imageReady && !lifetimeA->lastSuccess &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB) &&
            !captureImage(coreA, &sampleA, arguments[2]),
            "NULL load rejection invalidates even when old native image remains present");

    unsigned char* replacement = malloc(IMAGE_SIZE);
    FILE* reference = fopen(arguments[1], "rb");
    if (!replacement || !reference) return 2;
    bool exact = fread(replacement, 1, IMAGE_SIZE, reference) == IMAGE_SIZE &&
                 fgetc(reference) == EOF && !ferror(reference);
    fclose(reference);
    if (!exact) return 2;
    replacement[0x150] ^= 0x80;
    struct VFile* replacedRom = VFileMemChunk(replacement, IMAGE_SIZE);
    if (!replacedRom || !coreA->loadROM(coreA, replacedRom)) return 2;
    coreA->reset(coreA);
    struct ImageSample replacedSample;
    require(lifetimeA->generation == 4 && captureImage(coreA, &replacedSample, arguments[3]) &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "actual replacement captures independent changed-image hash without reviving old sample");

    boundaryWitness = &replacedSample;
    boundaryInvalidated = false;
    coreA->unloadROM(coreA);
    image = coreA->getMemoryBlock(coreA, 0, &imageLength);
    require(!image && !imageLength && boundaryImageLength == IMAGE_SIZE &&
            boundaryInvalidated && lifetimeA->generation == 5 && !lifetimeA->imageReady &&
            !sameImageLifetime(&replacedSample) && sameImageLifetime(&sampleB),
            "unload invalidates before actual ROM memory disappears");

    if (!loadReference(coreA, arguments[1]) || !captureImage(coreA, &sampleA, arguments[2]))
        return 2;
    struct VFile* failingRom = VFileMemChunk(replacement, IMAGE_SIZE);
    free(replacement);
    if (!failingRom) return 2;
    failingRom->map = rejectMap;
    boundaryWitness = &sampleA;
    boundaryInvalidated = false;
    loaded = coreA->loadROM(coreA, failingRom);
    image = coreA->getMemoryBlock(coreA, 0, &imageLength);
    require(!loaded && !image && !imageLength && boundaryInvalidated &&
            boundaryImageLength == IMAGE_SIZE && lifetimeA->generation == 7 &&
            lifetimeA->attempts == lifetimeA->completions && !lifetimeA->active &&
            !captureImage(coreA, &replacedSample, arguments[3]) && sameImageLifetime(&sampleB),
            "actual replacement map failure loses old ROM but cannot retain old image attribution");

    uint64_t oldAttachment = lifetimeA->attachment;
    uintptr_t oldOwner = (uintptr_t)coreA;
    boundaryInvalidated = false;
    destroyCore(coreA);
    require(boundaryInvalidated && !findLifetime(oldOwner) &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "deinit automatically drops owner before freeing core and leaves other core intact");

    boundaryWitness = NULL;
    struct mCore* coreC = createInitializedCore();
    if (!coreC) return 2;
        printf("OBSERVE: allocator reused old core address: %s\n",
            (uintptr_t)coreC == oldOwner ? "yes" : "no");
    struct Lifetime* lifetimeC = findLifetime((uintptr_t)coreC);
    struct ImageSample sampleC;
    require(lifetimeC && lifetimeC->attachment != oldAttachment &&
            loadReference(coreC, arguments[1]) && captureImage(coreC, &sampleC, arguments[2]) &&
            !sameImageLifetime(&sampleA) && sameImageLifetime(&sampleB),
            "new actual core receives fresh attachment regardless of allocator address reuse");

    lifetimeC->generation = UINT64_MAX;
    coreC->unloadROM(coreC);
    require(loadReference(coreC, arguments[1]) && lifetimeC->generation == UINT64_MAX &&
            lifetimeC->exhausted && !captureImage(coreC, &sampleC, arguments[2]) &&
            sameImageLifetime(&sampleB),
            "exhausted lifetime generation remains unsupported across unload and reload");

    destroyCore(coreC);
    destroyCore(coreB);
    S10ProbeSetLifetimeObserver(NULL);
    require(!lifetimes[0].owner && !lifetimes[1].owner,
            "all automatic owner bindings are removed by actual deinit");
    printf("PASS: twelve automatic core/image lifetime checks plus eleven CNG fixtures\n");
    printf("LIMIT: image-lifetime fixture only; reset/loadState/writes/guest/thread/publication eligibility not covered\n");
    return 0;
}
#endif