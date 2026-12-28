set -eu
printf '%s  %s\n' 679CD118A152446139624934636182C904F3DADAA0D3479756ACA7A9AC752252 /work/source.tar | sha256sum --check
source_check=$(mktemp -d /work/unified-source-check.XXXXXX)
trap 'rm -rf -- "$source_check"' EXIT
tar -xf /work/source.tar -C "$source_check"
patch --binary -d "$source_check" -p1 < /work/state-load-observer.patch
patch --binary -d "$source_check" -p1 < /work/reset-observer.patch
patch --binary --fuzz=0 -d "$source_check" -p1 < /work/named-load-observer.patch
patch --binary --fuzz=0 -d "$source_check" -p1 < /work/lifetime-observer.patch
patch --binary --fuzz=0 -d "$source_check" -p1 < /work/progress-evidence.patch
if [ "$#" -eq 1 ] && [ "$1" = '--prepare-source' ]; then
    if [ -e /work/source ] || [ -L /work/source ]; then
        printf '%s\n' 'Refusing to overwrite existing source' >&2
        exit 1
    fi
    cp -a "$source_check" /work/source
elif [ "$#" -ne 0 ]; then
    printf '%s\n' 'Unexpected build arguments' >&2
    exit 1
fi
cmp "$source_check/CMakeLists.txt" /work/source/CMakeLists.txt
cmp "$source_check/include/mgba/core/core.h" /work/source/include/mgba/core/core.h
cmp "$source_check/include/mgba/internal/gb/gb.h" /work/source/include/mgba/internal/gb/gb.h
cmp "$source_check/src/core/core.c" /work/source/src/core/core.c
cmp "$source_check/src/core/scripting.c" /work/source/src/core/scripting.c
cmp "$source_check/src/core/thread.c" /work/source/src/core/thread.c
cmp "$source_check/src/gb/core.c" /work/source/src/gb/core.c
cmp "$source_check/src/gba/core.c" /work/source/src/gba/core.c
cmp "$source_check/src/gb/gb.c" /work/source/src/gb/gb.c
cmp "$source_check/src/core/rewind.c" /work/source/src/core/rewind.c
cmp "$source_check/src/core/serialize.c" /work/source/src/core/serialize.c
cmp "$source_check/src/sm83/sm83.c" /work/source/src/sm83/sm83.c
cmake -S /work -B /work/build \
    -DCMAKE_SYSTEM_NAME=Windows \
    -DCMAKE_C_COMPILER=x86_64-w64-mingw32-gcc \
    -DCMAKE_CXX_COMPILER=x86_64-w64-mingw32-g++ \
    -DCMAKE_BUILD_TYPE=Release -DSKIP_GIT=ON \
    -DBUILD_STATIC=ON -DBUILD_SHARED=OFF -DBUILD_LTO=OFF \
    -DM_CORE_GB=ON -DM_CORE_GBA=OFF \
    -DBUILD_QT=OFF -DBUILD_SDL=OFF -DBUILD_GL=OFF \
    -DBUILD_GLES2=OFF -DBUILD_GLES3=OFF \
    -DBUILD_TEST=OFF -DBUILD_SUITE=OFF -DBUILD_HEADLESS=OFF \
    -DENABLE_SCRIPTING=OFF -DENABLE_DEBUGGERS=OFF \
    -DUSE_ZLIB=OFF -DUSE_MINIZIP=OFF -DUSE_LIBZIP=OFF \
    -DUSE_PNG=OFF -DUSE_SQLITE3=OFF -DUSE_FFMPEG=OFF \
    -DUSE_LZMA=OFF -DUSE_DISCORD_RPC=OFF -DUSE_ELF=OFF
cmake --build /work/build --target native_sampler_unified native_sampler_lifetime_unified_regression --parallel 2
cmake -S /work -B /work/build-scripting \
    -DCMAKE_SYSTEM_NAME=Windows \
    -DCMAKE_C_COMPILER=x86_64-w64-mingw32-gcc \
    -DCMAKE_CXX_COMPILER=x86_64-w64-mingw32-g++ \
    -DCMAKE_BUILD_TYPE=Release -DSKIP_GIT=ON \
    -DBUILD_STATIC=ON -DBUILD_SHARED=OFF -DBUILD_LTO=OFF \
    -DM_CORE_GB=ON -DM_CORE_GBA=ON \
    -DBUILD_QT=OFF -DBUILD_SDL=OFF -DBUILD_GL=OFF \
    -DBUILD_GLES2=OFF -DBUILD_GLES3=OFF \
    -DBUILD_TEST=OFF -DBUILD_SUITE=OFF -DBUILD_HEADLESS=OFF \
    -DENABLE_SCRIPTING=ON -DUSE_LUA=OFF -DUSE_JSON_C=OFF \
    -DUSE_FREETYPE=OFF -DUSE_PNG=OFF \
    -DUSE_ZLIB=OFF -DUSE_MINIZIP=OFF -DUSE_LIBZIP=OFF \
    -DUSE_SQLITE3=OFF -DUSE_FFMPEG=OFF -DUSE_LZMA=OFF \
    -DUSE_DISCORD_RPC=OFF -DUSE_ELF=OFF
cmake --build /work/build-scripting --target mgba --parallel 2