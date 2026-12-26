"""Генерация calendar.ico (16/32/48) — простая иконка-календарь."""
import struct
import os

BLUE = (0, 120, 212, 255)
WHITE = (240, 240, 240, 255)


def draw(s):
    u = s / 32.0
    px = [[(0, 0, 0, 0) for _ in range(s)] for _ in range(s)]

    def setpx(x, y, c):
        if 0 <= x < s and 0 <= y < s:
            px[y][x] = c

    def rect(x0, y0, x1, y1, c):
        for y in range(int(y0 * u), int(y1 * u)):
            for x in range(int(x0 * u), int(x1 * u)):
                setpx(x, y, c)

    # Кольца/binder'ы
    rect(9, 2, 12, 9, BLUE)
    rect(20, 2, 23, 9, BLUE)
    # Тело календаря
    rect(4, 6, 28, 29, WHITE)
    # Синяя шапка
    rect(4, 6, 28, 13, BLUE)
    # Дни
    for yy in (16, 20, 24):
        for xx in (7, 12, 17, 22):
            rect(xx, yy, xx + 2, yy + 2, BLUE)
    # Скругление углов
    for cx, cy in ((4, 6), (27, 6), (4, 28), (27, 28)):
        setpx(int(cx * u), int(cy * u), (0, 0, 0, 0))
    return px


def ico_bytes(images):
    out = struct.pack('<HHH', 0, 1, len(images))
    offset = 6 + 16 * len(images)
    entries = b''
    datas = b''
    for s, px in images:
        hdr = struct.pack('<IiiHHIIiiII', 40, s, s * 2, 1, 32, 0, 0, 0, 0, 0, 0)
        xor = bytearray()
        for y in range(s - 1, -1, -1):
            for x in range(s):
                r, g, b, a = px[y][x]
                xor += bytes((b, g, r, a))
        row_bytes = ((s + 31) // 32) * 4
        andmask = bytearray()
        for y in range(s - 1, -1, -1):
            row = bytearray(row_bytes)
            for x in range(s):
                if px[y][x][3] == 0:
                    row[x >> 3] |= (0x80 >> (x & 7))
            andmask += row
        data = hdr + bytes(xor) + bytes(andmask)
        entries += struct.pack('<BBBBHHII', s % 256, s % 256, 0, 0, 1, 32, len(data), offset)
        datas += data
        offset += len(data)
    return out + entries + datas


if __name__ == '__main__':
    target = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                          '..', 'CalendarFlyout', 'Assets', 'calendar.ico')
    os.makedirs(os.path.dirname(target), exist_ok=True)
    images = [(s, draw(s)) for s in (16, 32, 48)]
    with open(target, 'wb') as f:
        f.write(ico_bytes(images))
    print('OK:', os.path.abspath(target), os.path.getsize(target), 'bytes')