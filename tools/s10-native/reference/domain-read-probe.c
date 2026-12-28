#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define ROM_LENGTH 1048576u
#define BANK_LENGTH 16384u

struct mCore {
    uint8_t (*rawRead8)(struct mCore*, uint32_t, int);
};

struct mCoreMemoryBlock {
    uint32_t start;
    uint32_t end;
    uint32_t segmentStart;
};

struct mScriptMemoryDomain {
    struct mCore* core;
    struct mCoreMemoryBlock block;
};

struct ProbeString {
    char* buffer;
};

struct mScriptValue {
    struct {
        struct ProbeString* string;
    } value;
};

static uint8_t referenceRom[ROM_LENGTH];
static uint32_t expectedOffset;
static uint32_t checkedReads;
static uint32_t outsideReads;
static uint32_t mappingErrors;

static void* allocate(size_t length) {
    void* memory = calloc(length ? length : 1, 1);
    if (!memory) {
        fputs("Allocation failed\n", stderr);
        exit(2);
    }
    return memory;
}

static struct mScriptValue* mScriptStringCreateEmpty(uint32_t length) {
    struct mScriptValue* value = allocate(sizeof(*value));
    value->value.string = allocate(sizeof(*value->value.string));
    value->value.string->buffer = allocate(length);
    return value;
}

static void disposeValue(struct mScriptValue* value) {
    free(value->value.string->buffer);
    free(value->value.string);
    free(value);
}

static uint8_t probeRawRead8(struct mCore* core, uint32_t address, int segment) {
    (void)core;
    uint32_t physicalOffset;
    if (address < BANK_LENGTH && segment == 0) {
        physicalOffset = address;
    } else if (address >= BANK_LENGTH && address < 2 * BANK_LENGTH && segment > 0) {
        physicalOffset = (uint32_t)segment * BANK_LENGTH + address - BANK_LENGTH;
    } else {
        ++mappingErrors;
        return 0;
    }
    if (physicalOffset != expectedOffset++) {
        ++mappingErrors;
    }
    ++checkedReads;
    if (physicalOffset >= ROM_LENGTH) {
        ++outsideReads;
        return 0xFF;
    }
    return referenceRom[physicalOffset];
}

#include "pinned-domain-read.inc"

static int verifyRange(struct mScriptMemoryDomain* domain, uint32_t offset, uint32_t length) {
    expectedOffset = offset;
    struct mScriptValue* value = mScriptMemoryDomainReadRange(domain, offset, length);
    int matches = memcmp(value->value.string->buffer, referenceRom + offset, length) == 0;
    disposeValue(value);
    if (!matches || mappingErrors || expectedOffset != offset + length) {
        fprintf(stderr, "Range failed at 0x%X length %u\n", offset, length);
        return 0;
    }
    return 1;
}

int main(int argumentCount, char** arguments) {
    if (argumentCount != 2) {
        fputs("Expected one read-only reference ROM path\n", stderr);
        return 2;
    }
    FILE* input = fopen(arguments[1], "rb");
    if (!input) {
        fputs("Cannot open reference ROM\n", stderr);
        return 2;
    }
    size_t readLength = fread(referenceRom, 1, ROM_LENGTH, input);
    int extraByte = fgetc(input);
    int readError = ferror(input);
    fclose(input);
    if (readLength != ROM_LENGTH || extraByte != EOF || readError) {
        fputs("Reference ROM length/read mismatch\n", stderr);
        return 2;
    }

    struct mCore core = {probeRawRead8};
    struct mScriptMemoryDomain domain = {&core, {0, 0x8000, 0x4000}};
    uint8_t* reconstructed = allocate(ROM_LENGTH);
    for (uint32_t offset = 0; offset < ROM_LENGTH; offset += BANK_LENGTH) {
        expectedOffset = offset;
        struct mScriptValue* value = mScriptMemoryDomainReadRange(&domain, offset, BANK_LENGTH);
        memcpy(reconstructed + offset, value->value.string->buffer, BANK_LENGTH);
        disposeValue(value);
    }
    int completeMatch = memcmp(referenceRom, reconstructed, ROM_LENGTH) == 0;
    free(reconstructed);
    if (!completeMatch || mappingErrors || checkedReads != ROM_LENGTH || outsideReads) {
        fputs("Full physical-offset reconstruction failed\n", stderr);
        return 1;
    }

    const uint32_t boundaries[] = {0, 0x3FFF, 0x4000, 0x7FFF, 0x8000, 0xFFFF, 0x10000, 0xFFFFF};
    for (size_t boundaryIndex = 0; boundaryIndex < sizeof(boundaries) / sizeof(*boundaries); ++boundaryIndex) {
        uint32_t offset = boundaries[boundaryIndex];
        uint32_t length = offset == ROM_LENGTH - 1 ? 1 : 2;
        if (!verifyRange(&domain, offset, length)) {
            return 1;
        }
    }
    if (!verifyRange(&domain, 0, ROM_LENGTH)) {
        return 1;
    }

    expectedOffset = ROM_LENGTH;
    struct mScriptValue* outside = mScriptMemoryDomainReadRange(&domain, ROM_LENGTH, 1);
    int outsideReachedCore = outsideReads == 1 && (uint8_t)outside->value.string->buffer[0] == 0xFF;
    disposeValue(outside);
    if (!outsideReachedCore || mappingErrors) {
        fputs("Out-of-range API behavior differed from the controlled core\n", stderr);
        return 1;
    }
    puts("PASS: 64 chunks reconstruct every reference byte; all physical offsets and bank crossings checked");
    puts("PASS: one full-range read uses the same mapping; out-of-image read reaches core without domain rejection");
    puts("LIMIT: extracted domain C plus controlled core/string stubs; not mGBA/Lua ABI, patch, lifetime or live proof");
    return 0;
}