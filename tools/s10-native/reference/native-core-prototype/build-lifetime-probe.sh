set -eu
printf '%s  %s\n' 679CD118A152446139624934636182C904F3DADAA0D3479756ACA7A9AC752252 /work/source.tar | sha256sum --check
source_check=$(mktemp -d /work/lifetime-source-check.XXXXXX)
trap 'rm -rf -- "$source_check"' EXIT
tar -xf /work/source.tar -C "$source_check"
patch --binary -d "$source_check" -p1 < /work/state-load-observer.patch
patch --binary -d "$source_check" -p1 < /work/reset-observer.patch
patch --binary --fuzz=0 -d "$source_check" -p1 < /work/named-load-observer.patch
patch --binary --fuzz=0 -d "$source_check" -p1 < /work/lifetime-observer.patch
cmp "$source_check/src/gb/core.c" /work/source/src/gb/core.c
cmp "$source_check/src/gb/gb.c" /work/source/src/gb/gb.c
cmp "$source_check/src/core/rewind.c" /work/source/src/core/rewind.c
cmp "$source_check/src/core/serialize.c" /work/source/src/core/serialize.c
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
cmake --build /work/build --target native_sampler_lifetime native_sampler_per_core_lifetime_regression --parallel 2