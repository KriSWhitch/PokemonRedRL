static void _GBCoreChecksum(const struct mCore* core, void* data, enum mCoreChecksumType type) {
	const struct GB* gb = (const struct GB*) core->board;
	switch (type) {
	case mCHECKSUM_CRC32:
		memcpy(data, &gb->romCrc32, sizeof(gb->romCrc32));
		break;
	case mCHECKSUM_MD5:
		if (gb->romVf) {
			md5File(gb->romVf, data);
		} else if (gb->memory.rom && gb->isPristine) {
			md5Buffer(gb->memory.rom, gb->pristineRomSize, data);
		} else {
			md5Buffer("", 0, data);
		}
		break;
	case mCHECKSUM_SHA1:
		if (gb->romVf) {
			sha1File(gb->romVf, data);
		} else if (gb->memory.rom && gb->isPristine) {
			sha1Buffer(gb->memory.rom, gb->pristineRomSize, data);
		} else {
			sha1Buffer("", 0, data);
		}
		break;
	}
	return;
}