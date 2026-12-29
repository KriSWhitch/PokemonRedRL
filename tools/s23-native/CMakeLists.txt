cmake_minimum_required(VERSION 3.21)
project(s23_owner_frame_probe C CXX)

# mGBA script bindings compare type names by pointer. LTO splits those string
# literals, so every mCore method on `emu` fails with "Invalid key".
set(BUILD_LTO OFF CACHE BOOL "" FORCE)
add_subdirectory(/source "${CMAKE_BINARY_DIR}/mgba")
# Public structs change layout with these, so consumers need the library's
# directory-level definitions as well as the target properties.
get_target_property(mgba_definitions mgba COMPILE_DEFINITIONS)
get_directory_property(mgba_directory_definitions DIRECTORY /source COMPILE_DEFINITIONS)
list(APPEND mgba_definitions ${mgba_directory_definitions})
add_executable(s23-owner-frame-probe owner-frame-probe.c)
target_compile_definitions(s23-owner-frame-probe PRIVATE ${mgba_definitions})
target_link_libraries(s23-owner-frame-probe mgba)
# zlib itself is linked through mgba; the fixture only needs its header.
find_path(S23_ZLIB_INCLUDE_DIR zlib.h REQUIRED)
target_include_directories(s23-owner-frame-probe PRIVATE ${S23_ZLIB_INCLUDE_DIR})

enable_language(RC)
add_executable(s23-managed-host managed-host.c managed-host.rc)
target_compile_definitions(s23-managed-host PRIVATE ${mgba_definitions})
target_include_directories(s23-managed-host PRIVATE ${S23_ZLIB_INCLUDE_DIR})
target_link_libraries(s23-managed-host mgba ws2_32 shell32)
