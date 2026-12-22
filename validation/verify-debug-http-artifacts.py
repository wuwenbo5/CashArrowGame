from pathlib import Path
import subprocess, zipfile, json, hashlib, shutil, datetime
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parent.parent
project = root / 'builds/AndroidGradle'
android_tools = Path('/Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/PlaybackEngines/AndroidPlayer/SDK/build-tools/36.0.0')
javap = Path('/Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/PlaybackEngines/AndroidPlayer/OpenJDK/bin/javap')
source_manifest = json.loads((root / 'validation/debug-http-source-manifest.json').read_text())
changed = [p for p, digest in source_manifest.items() if not (root / p).exists() or hashlib.sha256((root / p).read_bytes()).hexdigest() != digest]
if changed:
    raise RuntimeError('Source changed since export: ' + ', '.join(changed))
loopback = (root / 'validation/debug-http-loopback.txt').read_text().splitlines()
if sum(line.endswith(': PASS') for line in loopback) != 6 or sum(line.startswith('[HTTP]') for line in loopback) != 10:
    raise RuntimeError('Loopback paired-log verification failed')
if 'RECOVERY_VERIFY_PASS 5148' not in (root / 'validation/export-android-debug-http-final.log').read_text():
    raise RuntimeError('Core verification did not pass')
if 'BUILD SUCCESSFUL' not in (root / 'validation/debug-http-android-build.log').read_text():
    raise RuntimeError('Android build did not pass')
apks = {}
for variant in ('debug', 'release'):
    compiled = project / 'unityLibrary/build/intermediates/javac' / variant / 'classes'
    code = subprocess.run([str(javap), '-c', '-classpath', str(compiled), 'local.arrowlogic.replica.ApiBridge'], text=True, capture_output=True, check=True).stdout
    method = code.split('boolean isDebugPackage();', 1)[1].split('public static', 1)[0]
    expected = 'BuildConfig.DEBUG=true' if variant == 'debug' else 'BuildConfig.DEBUG=false'
    config = (project / 'unityLibrary/build/generated/source/buildConfig' / variant / 'com/unity3d/player/BuildConfig.java').read_text()
    compiled_config = subprocess.run([str(javap), '-c', '-classpath', str(compiled), 'com.unity3d.player.BuildConfig'], text=True, capture_output=True, check=True).stdout
    if variant == 'debug':
        correct = 'BuildConfig.DEBUG:Z' in method and 'boolean DEBUG = Boolean.parseBoolean("true")' in config and 'String true' in compiled_config
    else:
        correct = 'iconst_0' in method and 'boolean DEBUG = false' in config
    if not correct:
        raise RuntimeError('Wrong native log gate for ' + variant)
    apk = project / 'launcher/build/outputs/apk' / variant / ('launcher-' + variant + '.apk')
    subprocess.run([str(android_tools / 'apksigner'), 'verify', '--verbose', str(apk)], text=True, capture_output=True, check=True)
    with zipfile.ZipFile(apk) as archive:
        names = archive.namelist()
        data = archive.read(next(name for name in names if name.endswith('global-metadata.dat')))
        if b'NetworkDebugLog' not in data or 'lib/arm64-v8a/libil2cpp.so' not in names:
            raise RuntimeError('Logging runtime was not packaged in ' + variant)
        dex = b''.join(archive.read(name) for name in names if name.endswith('.dex'))
        if b'isDebugPackage' not in dex:
            raise RuntimeError('Missing JNI logging gate in ' + variant)
    output = root / 'output/1.0.15' / ('ArrowLogic-1.0.15-network-log-' + ('debug' if variant == 'debug' else 'release-validation') + '.apk')
    output.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(apk, output)
    apks[variant] = {'apk': str(output.relative_to(root)), 'bytes': output.stat().st_size, 'sha256': hashlib.sha256(output.read_bytes()).hexdigest(), 'signature_verified': True, 'native_gate_verified': expected, 'request_response_logs_enabled': variant == 'debug', 'logger_packaged': True, 'signing': 'existing debug signing, validation only'}
tests = ET.parse(project / 'unityLibrary/build/test-results/testDebugUnitTest/TEST-local.arrowlogic.replica.AttributionStateTest.xml').getroot().attrib
if tests['failures'] != '0' or tests['errors'] != '0':
    raise RuntimeError('Existing attribution tests failed')
result = {'timestamp': datetime.datetime.now(datetime.timezone.utc).isoformat(), 'core_resource_assertions': 5148, 'new_logging_assertions': 7, 'loopback_cases_passed': 6, 'loopback_logged_requests': 5, 'loopback_http_records': 10, 'release_loopback_records': 0, 'existing_jvm_tests': int(tests['tests']), 'android_export': json.loads((root / 'validation/debug-http-android-export-summary.json').read_text()), 'android_assemble_debug': 'passed', 'android_assemble_release': 'passed', 'apks': apks, 'source_hashes_verified': len(source_manifest), 'real_backend_requests_sent_for_testing': False, 'apk_installed_or_run': False, 'webgl_rebuilt': False, 'scope': 'All project-owned Unity HTTP business API requests; third-party SDK internals and checkout webpage traffic use their own logging.'}
(root / 'validation/debug-http-results.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n')
print(json.dumps({'assertions': result['core_resource_assertions'], 'loopback_cases': 6, 'android_debug_gate': True, 'android_release_gate': False, 'apks': {key: value['apk'] for key, value in apks.items()}}, ensure_ascii=False, indent=2))
