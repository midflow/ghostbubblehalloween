"""Require ARM64 ELF load segments compatible with 16 KiB pages in both APKs and QA bundles."""
import struct,sys,zipfile

def audit(archive,prefix=""):
    libraries = [name for name in archive.namelist() if name.endswith(".so")]
    if prefix+"lib/arm64-v8a/libil2cpp.so" not in libraries:
        raise ValueError("Expected an ARM64 IL2CPP APK")
    for path in libraries:
        with archive.open(path) as source:
            header = source.read(64)
            if header[:6] != b"\x7fELF\x02\x01" or struct.unpack_from("<H", header, 18)[0] != 183:
                raise ValueError(f"Expected ARM64 little endian ELF in {path}")
            source.seek(struct.unpack_from("<Q", header, 32)[0])
            size, count = struct.unpack_from("<HH", header, 54)
            loads = []
            for _ in range(count):
                kind, flags, offset, address, physical, stored, memory, align = struct.unpack_from("<II6Q", source.read(size))
                if kind == 1:
                    if align < 16384 or align & (align - 1) or (address - offset) % 16384:
                        raise ValueError(f"Unaligned LOAD segment in {path}")
                    loads.append(align)
            if not loads:
                raise ValueError(f"No LOAD segments in {path}")
            print(path, "LOAD alignment", loads)

if __name__=="__main__":
    for name in sys.argv[1:]:
        print(name.split("/")[-1])
        with zipfile.ZipFile(name) as archive:
            audit(archive,"base/" if name.endswith(".aab") else "")
