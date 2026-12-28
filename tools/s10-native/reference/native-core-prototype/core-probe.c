#define main fixture_probe_entry
#include "capture-probe.c"
#undef main
#include <fcntl.h>
#include <mgba/core/core.h>
#include <mgba/core/config.h>
#include <mgba/gb/core.h>
#include <mgba-util/vfs.h>

static enum Outcome captureCore(struct mCore* core, struct Capture* result,
                                uint64_t generation, bool lifecycleSupported) {
    struct Source source;
    memset(&source, 0, sizeof(source));
    source.image = core->getMemoryBlock(core, 0, &source.length);
    const uint32_t addresses[4] = { 0xD356, 0xD5A2, 0xD74B, 0xD867 };
    for (size_t index = 0; index < 4; ++index)
        source.ram[index] = (unsigned char)core->busRead8(core, addresses[index]);
    source.generation = generation;
    source.lifecycleSupported = lifecycleSupported;
    struct Control control = { 0, 5000, false };
    return capture(&source, &control, result, NULL);
}

int main(int argumentCount, char** arguments) {
    if (fixture_probe_entry(argumentCount, arguments)) return 1;
    struct mCore* core = GBCoreCreate();
    if (!core || !core->init(core)) return 2;
    mCoreInitConfig(core, NULL);
    struct VFile* rom = VFileOpen(arguments[1], O_RDONLY);
    if (!rom || !core->loadROM(core, rom)) return 2;
    core->reset(core);
    const uint32_t addresses[4] = { 0xD356, 0xD5A2, 0xD74B, 0xD867 };
    const unsigned char values[4] = { 0x12, 0x34, 0x56, 0x78 };
    for (size_t index = 0; index < 4; ++index)
        core->busWrite8(core, addresses[index], values[index]);
    struct Capture result;
    enum Outcome outcome = captureCore(core, &result, 1, true);
    require(outcome == CAPTURED && matchesHex(result.digest, arguments[2]) &&
            memcmp(result.ram, values, 4) == 0,
            "actual GB cartridge accessor and bus RAM associate in single-threaded capture");

    unsigned char checksumBefore[20], checksumAfter[20];
    core->checksum(core, checksumBefore, mCHECKSUM_SHA1);
    unsigned char originalByte = (unsigned char)core->rawRead8(core, 0x150, 0);
        core->rawWrite8(core, 0x150, 0, originalByte ^ 0x80);
    outcome = captureCore(core, &result, 2, true);
    require(outcome == CAPTURED && matchesHex(result.digest, arguments[3]),
            "actual core ROM patch changes native capture to independent mutated digest");
    core->checksum(core, checksumAfter, mCHECKSUM_SHA1);
    require(memcmp(checksumBefore, checksumAfter, 20) == 0,
            "actual core checksum remains unchanged after active ROM patch");

    size_t stateSize = core->stateSize(core);
    if (!stateSize || stateSize > IMAGE_SIZE) return 2;
    void* state = malloc(stateSize);
    if (!state || !core->saveState(core, state)) return 2;
    core->busWrite8(core, addresses[0], 0xEE);
    if (!core->loadState(core, state)) return 2;
    outcome = captureCore(core, &result, 3, true);
    require(outcome == CAPTURED && result.ram[0] == values[0] &&
            result.generation == 3 && matchesHex(result.digest, arguments[3]),
            "actual native state restore recovers RAM; harness generation remains external");
    free(state);

    outcome = captureCore(core, &result, 3, false);
    require(outcome == UNSUPPORTED && isEmpty(&result),
            "actual core bytes cannot bypass unknown lifecycle-support gate");
    core->reset(core);
    outcome = captureCore(core, &result, 4, true);
    require(outcome == CAPTURED && matchesHex(result.digest, arguments[3]),
            "actual core reset does not silently hash pristine backing file");

    mCoreConfigDeinit(&core->config);
    core->deinit(core);
    printf("PASS: six actual-core checks plus eleven CNG fixture checks; no frontend, Lua, threads or eligible progress\n");
    printf("LIMIT: generations and lifecycle flag are harness-controlled; no automatic hook coverage is proven\n");
    return 0;
}