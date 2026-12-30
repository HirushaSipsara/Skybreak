"""Fetches the 24 CC0 recordings used by layers.py into <work folder>/recordings and converts them to <work folder>/wav (48 kHz).
Usage: recordings.py <work folder>   (ffmpeg must be on PATH). Titles and authors: Docs/ASSET_CREDITS.md."""
import os, subprocess, sys, time, urllib.request
LIST = '''gun 93/93979_1267745
gun 94/94118_1554918
gun 94/94119_1554918
gun 152/152322_1941307
gun 160/160880_2220466
gun 194/194312_3402385
gun 214/214990_2737063
gun 232/232936_181941
gun 264/264779_2886479
roar 328/328538_5411212
roar 399/399361_5411212
gun 440/440146_3667999
gun 450/450768_8231265
gun 466/466867_8430571
roar 487/487513_10418401
roar 489/489901_10418401
cave 512/512513_8644110
cave 530/530161_2683450
gun 541/541818_9250976
gun 550/550379_4336114
roar 620/620563_6566796
step 677/677069_13504080
gun 678/678455_14687392
gun 678/678456_14687392'''
work = sys.argv[1]
for d in ('recordings', 'wav'): os.makedirs(os.path.join(work, d), exist_ok=True)
for line in LIST.splitlines():
    kind, path = line.split(); name = f"{kind}_{path.split('/')[1].split('_')[0]}"
    mp3, wav = os.path.join(work, 'recordings', name + '.mp3'), os.path.join(work, 'wav', name + '.wav')
    if not os.path.exists(mp3):
        data = urllib.request.urlopen(urllib.request.Request(f'https://cdn.freesound.org/previews/{path}-hq.mp3', headers={'User-Agent': 'Mozilla/5.0'}), timeout=60).read(); open(mp3, 'wb').write(data); time.sleep(.4)
    if not os.path.exists(wav): subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', mp3, '-ar', '48000', '-c:a', 'pcm_s16le', wav], check=True)
print(len(LIST.splitlines()), 'recordings ready')
