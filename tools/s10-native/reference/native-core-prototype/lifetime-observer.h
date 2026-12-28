#ifndef S10_LIFETIME_OBSERVER_H
#define S10_LIFETIME_OBSERVER_H
#include <stdbool.h>
#include <stddef.h>
struct mCore;
enum S10LifetimeEvent {
    S10_CORE_INIT,
    S10_IMAGE_LOAD_BEGIN,
    S10_IMAGE_LOAD_END,
    S10_IMAGE_PATCH_BEGIN,
    S10_IMAGE_PATCH_END,
    S10_IMAGE_UNLOAD,
    S10_CORE_DEINIT,
    S10_SAVEDATA_RESTORE_BEGIN,
    S10_SAVEDATA_RESTORE_END,
    S10_SAVEDATA_LOAD_BEGIN,
    S10_SAVEDATA_LOAD_END
};
void S10ProbeSetLifetimeObserver(void (*observer)(struct mCore*, enum S10LifetimeEvent, bool));
void S10ProbeSetWriteObserver(void (*observer)(struct mCore*));
void S10ProbeSetWramAliasObserver(void (*observer)(struct mCore*));
void S10ProbeSetRomAliasObserver(void (*observer)(struct mCore*));
void S10ProbeSetMemoryAliasObserver(void (*observer)(struct mCore*, size_t));
void S10ProbeSetExecutionObserver(void (*observer)(struct mCore*, bool));
struct SM83Core;
void S10ProbeSetCpuExecutionObserver(void (*observer)(struct SM83Core*, bool));
void S10ProbeDispatchCpuExecution(struct SM83Core* cpu, bool entering);
size_t S10ProbeCopyRom(struct mCore* core, void* destination, size_t capacity);
#endif