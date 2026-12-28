#include <stdbool.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum mCoreChecksumType { mCHECKSUM_CRC32, mCHECKSUM_MD5, mCHECKSUM_SHA1 };
struct VFile { const unsigned char* bytes; size_t size; };
struct GB {
    uint32_t romCrc32;
    struct VFile* romVf;
    struct { unsigned char* rom; } memory;
    bool isPristine;
    size_t pristineRomSize;
};
struct mCore { struct GB* board; };

enum ProbeSource { SOURCE_NONE, SOURCE_FILE, SOURCE_BUFFER };
static enum ProbeSource observedSource;
static const void* observedBytes;
static size_t observedSize;
static unsigned int checks;

static void recordSource(void* output, size_t outputSize,
                         enum ProbeSource source, const void* bytes, size_t size) {
    observedSource = source;
    observedBytes = bytes;
    observedSize = size;
    memset(output, 0, outputSize);
}

static void md5File(struct VFile* file, void* output) {
    recordSource(output, 16, SOURCE_FILE, file->bytes, file->size);
}

static void sha1File(struct VFile* file, void* output) {
    recordSource(output, 20, SOURCE_FILE, file->bytes, file->size);
}

static void md5Buffer(const void* bytes, size_t size, void* output) {
    recordSource(output, 16, SOURCE_BUFFER, bytes, size);
}

static void sha1Buffer(const void* bytes, size_t size, void* output) {
    recordSource(output, 20, SOURCE_BUFFER, bytes, size);
}

#include "checksum-source-current.inc"

static void require(bool condition, const char* name) {
    if (!condition) {
        fprintf(stderr, "FAIL: %s\n", name);
        exit(1);
    }
    ++checks;
    printf("PASS: %s\n", name);
}

int main(void) {
    const unsigned char fileBytes[] = { 0x11, 0x22, 0x33, 0x44 };
    unsigned char imageBytes[] = { 0x55, 0x66, 0x77, 0x88 };
    struct VFile file = { fileBytes, sizeof(fileBytes) };
    struct GB gameBoy = {
        .romCrc32 = UINT32_C(0x12345678),
        .romVf = &file,
        .memory = { imageBytes },
        .isPristine = false,
        .pristineRomSize = sizeof(imageBytes)
    };
    struct mCore core = { &gameBoy };
    unsigned char output[20];

    _GBCoreChecksum(&core, output, mCHECKSUM_SHA1);
    require(observedSource == SOURCE_FILE && observedBytes == fileBytes &&
            observedSize == sizeof(fileBytes),
            "non-pristine SHA1 selects backing file, not active image");

    imageBytes[0] ^= 0xFF;
    _GBCoreChecksum(&core, output, mCHECKSUM_SHA1);
    require(observedSource == SOURCE_FILE && observedBytes == fileBytes,
            "changed active image does not change selected SHA1 source");

    _GBCoreChecksum(&core, output, mCHECKSUM_MD5);
    require(observedSource == SOURCE_FILE && observedBytes == fileBytes &&
            observedSize == sizeof(fileBytes),
            "MD5 has the same backing-file preference");

    observedSource = SOURCE_NONE;
    _GBCoreChecksum(&core, output, mCHECKSUM_CRC32);
    uint32_t returnedCrc;
    memcpy(&returnedCrc, output, sizeof(returnedCrc));
    require(observedSource == SOURCE_NONE && returnedCrc == gameBoy.romCrc32,
            "CRC32 returns stored value without hashing current bytes");

    gameBoy.romVf = NULL;
    gameBoy.isPristine = true;
    _GBCoreChecksum(&core, output, mCHECKSUM_SHA1);
    require(observedSource == SOURCE_BUFFER && observedBytes == imageBytes &&
            observedSize == sizeof(imageBytes),
            "fileless pristine SHA1 selects active image buffer");

    gameBoy.isPristine = false;
    _GBCoreChecksum(&core, output, mCHECKSUM_SHA1);
    require(observedSource == SOURCE_BUFFER && observedSize == 0,
            "fileless non-pristine SHA1 selects empty buffer");

    gameBoy.memory.rom = NULL;
    _GBCoreChecksum(&core, output, mCHECKSUM_SHA1);
    require(observedSource == SOURCE_BUFFER && observedSize == 0,
            "missing ROM SHA1 also selects empty buffer");

    printf("PASS: %u source-selection checks; hash backends are recording stubs, not cryptographic or runtime verification\n", checks);
    return 0;
}