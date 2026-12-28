set -eu
mkdir -p /work/source
tar -xf /work/source.tar -C /work/source
patch --binary --dry-run -d /work/source -p1 < /work/state-load-observer.patch
patch --binary -d /work/source -p1 < /work/state-load-observer.patch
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
cmake --build /work/build --target native_sampler_lifecycle --parallel 2