#ifndef _WIN32_WINNT
#define _WIN32_WINNT 0x0600
#endif

#include <windows.h>
#include <fcntl.h>
#include <io.h>
#include <stdio.h>

int main(void) {
    if (_setmode(_fileno(stdout), _O_BINARY) < 0 ||
        fputs("S29-READY 3\n", stdout) < 0 || fflush(stdout)) return 1;
    if (getchar() == EOF) return 2;
    Sleep(30000);
    return 3;
}
