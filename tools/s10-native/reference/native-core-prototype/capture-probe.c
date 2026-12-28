#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <bcrypt.h>
#include <stdbool.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define IMAGE_SIZE 1048576u
#define NT_OK(status) ((NTSTATUS)(status) >= 0)

enum Outcome { CAPTURED, UNSUPPORTED, CANCELLED, EXPIRED, NATIVE_ERROR };
struct Source {
    unsigned char* image;
    size_t length;
    unsigned char ram[4];
    uint64_t generation;
    bool lifecycleSupported;
};
struct Control { uint64_t now; uint64_t deadline; bool cancelled; };
struct Capture { unsigned char digest[32]; unsigned char ram[4]; uint64_t generation; };
typedef void (*AfterCopy)(struct Source*, struct Control*);
static unsigned int activeImages, activeProviders, activeHashes, checks;

static enum Outcome boundary(const struct Control* control) {
    if (control->cancelled) return CANCELLED;
    if (control->now >= control->deadline) return EXPIRED;
    return CAPTURED;
}

static enum Outcome capture(struct Source* source, struct Control* control,
                            struct Capture* output, AfterCopy afterCopy) {
    memset(output, 0, sizeof(*output));
    enum Outcome outcome = boundary(control);
    if (outcome != CAPTURED) return outcome;
    if (!source->lifecycleSupported || !source->image || source->length != IMAGE_SIZE)
        return UNSUPPORTED;

    unsigned char* image = malloc(IMAGE_SIZE);
    if (!image) return NATIVE_ERROR;
    ++activeImages;
    BCRYPT_ALG_HANDLE provider = NULL;
    BCRYPT_HASH_HANDLE hash = NULL;
    struct Capture pending;
    memset(&pending, 0, sizeof(pending));
    memcpy(image, source->image, IMAGE_SIZE);
    memcpy(pending.ram, source->ram, sizeof(pending.ram));
    pending.generation = source->generation;
    if (afterCopy) afterCopy(source, control);
    outcome = boundary(control);
    if (outcome != CAPTURED) goto cleanup;

    outcome = NATIVE_ERROR;
    if (!NT_OK(BCryptOpenAlgorithmProvider(&provider, BCRYPT_SHA256_ALGORITHM, NULL, 0)))
        goto cleanup;
    ++activeProviders;
    if (!NT_OK(BCryptCreateHash(provider, &hash, NULL, 0, NULL, 0, 0))) goto cleanup;
    ++activeHashes;
    if (!NT_OK(BCryptHashData(hash, image, IMAGE_SIZE, 0))) goto cleanup;
    if (!NT_OK(BCryptFinishHash(hash, pending.digest, sizeof(pending.digest), 0)))
        goto cleanup;
    outcome = boundary(control);
    if (outcome != CAPTURED) goto cleanup;
    if (!source->lifecycleSupported || source->generation != pending.generation) {
        outcome = UNSUPPORTED;
        goto cleanup;
    }
    *output = pending;

cleanup:
    if (hash) { BCryptDestroyHash(hash); --activeHashes; }
    if (provider) { BCryptCloseAlgorithmProvider(provider, 0); --activeProviders; }
    SecureZeroMemory(image, IMAGE_SIZE);
    free(image);
    --activeImages;
    return outcome;
}

static bool isEmpty(const struct Capture* captureValue) {
    struct Capture empty;
    memset(&empty, 0, sizeof(empty));
    return memcmp(captureValue, &empty, sizeof(empty)) == 0;
}

static bool matchesHex(const unsigned char* bytes, const char* expected) {
    if (strlen(expected) != 64) return false;
    const char* digits = "0123456789ABCDEF";
    for (size_t index = 0; index < 32; ++index) {
        if (digits[bytes[index] >> 4] != expected[index * 2] ||
            digits[bytes[index] & 15] != expected[index * 2 + 1]) return false;
    }
    return true;
}

static void require(bool condition, const char* name) {
    if (!condition || activeImages || activeProviders || activeHashes) {
        fprintf(stderr, "FAIL: %s (resources %u/%u/%u)\n", name,
                activeImages, activeProviders, activeHashes);
        exit(1);
    }
    ++checks;
    printf("PASS: %s\n", name);
}

static void mutateBytes(struct Source* source, struct Control* control) {
    (void)control;
    source->image[0x150] ^= 0x80;
    source->ram[0] ^= 0x80;
}

static void changeGeneration(struct Source* source, struct Control* control) {
    (void)control;
    ++source->generation;
}

static void expireCapture(struct Source* source, struct Control* control) {
    (void)source;
    control->now = control->deadline;
}

static void cancelCapture(struct Source* source, struct Control* control) {
    (void)source;
    control->cancelled = true;
}

int main(int argumentCount, char** arguments) {
    if (argumentCount != 4) {
        fprintf(stderr, "Usage: probe ROM pristine_SHA256 mutated_SHA256\n");
        return 2;
    }
    FILE* file = fopen(arguments[1], "rb");
    if (!file) return 2;
    unsigned char* image = malloc(IMAGE_SIZE);
    if (!image) { fclose(file); return 2; }
    size_t read = fread(image, 1, IMAGE_SIZE, file);
    bool exactLength = read == IMAGE_SIZE && fgetc(file) == EOF && !ferror(file);
    fclose(file);
    if (!exactLength) { free(image); return 2; }

    struct Source source = { image, IMAGE_SIZE, { 0x12, 0x34, 0x56, 0x78 }, 7, true };
    struct Control control = { 0, 5000, false };
    struct Capture result;
    enum Outcome outcome = capture(&source, &control, &result, NULL);
    require(outcome == CAPTURED && matchesHex(result.digest, arguments[2]) &&
            result.generation == 7 && memcmp(result.ram, source.ram, 4) == 0,
            "CNG capture matches independent pristine SHA256 and fixture RAM");

    image[0x150] ^= 0x80;
    outcome = capture(&source, &control, &result, NULL);
    require(outcome == CAPTURED && matchesHex(result.digest, arguments[3]) &&
            !matchesHex(result.digest, arguments[2]),
            "changed active image matches independent mutated hash, not unchanged file");
    image[0x150] ^= 0x80;

    outcome = capture(&source, &control, &result, mutateBytes);
    require(outcome == CAPTURED && matchesHex(result.digest, arguments[2]) &&
            result.ram[0] == 0x12 && source.ram[0] == 0x92,
            "owned image and RAM remain immutable after source-byte mutation");
    mutateBytes(&source, &control);

    outcome = capture(&source, &control, &result, changeGeneration);
    require(outcome == UNSUPPORTED && isEmpty(&result),
            "generation change invalidates publication without partial output");
    source.lifecycleSupported = false;
    outcome = capture(&source, &control, &result, NULL);
    require(outcome == UNSUPPORTED && isEmpty(&result),
            "unknown lifecycle support fails closed");
    source.lifecycleSupported = true;
    source.length = IMAGE_SIZE - 1;
    outcome = capture(&source, &control, &result, NULL);
    require(outcome == UNSUPPORTED && isEmpty(&result),
            "unsupported image geometry is rejected before copying");
    source.length = IMAGE_SIZE;

    control.cancelled = true;
    outcome = capture(&source, &control, &result, NULL);
    require(outcome == CANCELLED && isEmpty(&result), "pre-cancellation emits no capture");
    control.cancelled = false;
    control.now = 5000;
    outcome = capture(&source, &control, &result, NULL);
    require(outcome == EXPIRED && isEmpty(&result), "original expired deadline is not renewed");
    control.now = 0;
    outcome = capture(&source, &control, &result, expireCapture);
    require(outcome == EXPIRED && isEmpty(&result), "expiry after copy releases owned resources");
    control.now = 0;
    outcome = capture(&source, &control, &result, cancelCapture);
    require(outcome == CANCELLED && isEmpty(&result), "cancellation after copy releases resources");
    control.cancelled = false;

    LARGE_INTEGER frequency, started, finished;
    QueryPerformanceFrequency(&frequency);
    QueryPerformanceCounter(&started);
    bool repeated = true;
    for (unsigned int index = 0; index < 64; ++index) {
        outcome = capture(&source, &control, &result, NULL);
        if (outcome != CAPTURED || !matchesHex(result.digest, arguments[2]) ||
            activeImages || activeProviders || activeHashes) repeated = false;
    }
    QueryPerformanceCounter(&finished);
    require(repeated, "64 repeated CNG captures release image/provider/hash resources");
    printf("MEASURE: 64 fixture captures %.3f ms total; not emulator or wire latency\n",
           (double)(finished.QuadPart - started.QuadPart) * 1000.0 / frequency.QuadPart);
    free(image);
    printf("PASS: %u mechanical capture checks; RAM/generation are fixtures, not mGBA evidence\n", checks);
    return 0;
}