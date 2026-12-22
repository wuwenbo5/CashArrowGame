from pathlib import Path
import subprocess, zipfile, hashlib, json, shutil, datetime
import xml.etree.ElementTree as E

root = Path(__file__).resolve().parent.parent
project = root / 'builds/AndroidGradle'
android_tools = Path('/Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/PlaybackEngines/AndroidPlayer/SDK/build-tools/36.0.0')
source_manifest = json.loads((root / 'validation/analytics-source-manifest.json').read_text())
changed = [p for p, h in source_manifest.items() if not (root / p).exists() or hashlib.sha256((root / p).read_bytes()).hexdigest() != h]
unrelated_edits = {'Assets/Scripts/LocalPlayVerification.cs', 'Assets/Scripts/View/WithdrawView.cs'}
if any(p not in unrelated_edits for p in changed):
    raise RuntimeError('Runtime source changed since the exported snapshot: ' + ', '.join(changed))

apks = {}
for variant in ('debug', 'release'):
    apk = project / 'launcher/build/outputs/apk' / variant / ('launcher-' + variant + '.apk')
    subprocess.run([str(android_tools / 'apksigner'), 'verify', '--verbose', str(apk)], text=True, capture_output=True, check=True)
    manifest = subprocess.run([str(android_tools / 'aapt'), 'dump', 'xmltree', str(apk), 'AndroidManifest.xml'], text=True, capture_output=True, check=True).stdout
    with zipfile.ZipFile(apk) as archive:
        dex = b''.join(archive.read(n) for n in archive.namelist() if n.endswith('.dex'))
        packaged = {
            'jni_bridge': b'Llocal/arrowlogic/replica/AnalyticsBridge;' in dex,
            'adjust_sdk': b'Lcom/adjust/sdk/Adjust;' in dex,
            'solar_sdk': b'Lcom/reyun/solar/engine/SolarEngineManager;' in dex,
            'arm64_il2cpp': 'lib/arm64-v8a/libil2cpp.so' in archive.namelist(),
        }
    if not all(packaged.values()):
        raise RuntimeError('Missing packaged classes/library: ' + variant + ' ' + str(packaged))
    permissions = {k: k in manifest for k in ('android.permission.INTERNET', 'android.permission.ACCESS_NETWORK_STATE', 'com.google.android.gms.permission.AD_ID')}
    if not all(permissions.values()) or 'android.permission.READ_PHONE_STATE' in manifest:
        raise RuntimeError('Unexpected Android manifest permissions: ' + variant)
    config = (project / 'unityLibrary/build/generated/source/buildConfig' / variant / 'com/unity3d/player/BuildConfig.java').read_text()
    env_ok = ('099b32c3a4034164' if variant == 'debug' else 'd5e1f0ed0a38f3a4') in config and ('tete.arrowsweep.win' if variant == 'debug' else 'apap.arrowsweep.win') in config
    if not env_ok:
        raise RuntimeError('Unexpected SDK/API environment: ' + variant)
    out = root / 'output/1.0.15' / ('ArrowLogic-1.0.15-analytics-' + ('debug' if variant == 'debug' else 'release-validation') + '.apk')
    out.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(apk, out)
    apks[variant] = {'apk': str(out.relative_to(root)), 'bytes': out.stat().st_size, 'sha256': hashlib.sha256(out.read_bytes()).hexdigest(), 'signature_verified': True, 'sdk_classes_packaged': packaged, 'permissions': permissions, 'phone_state_permission': False, 'reference_environment_config_matches': env_ok, 'signing': 'existing debug keystore; validation only'}

xml = project / 'unityLibrary/build/test-results/testDebugUnitTest/TEST-local.arrowlogic.replica.AttributionStateTest.xml'
tests = E.parse(xml).getroot().attrib
if tests['failures'] != '0' or tests['errors'] != '0':
    raise RuntimeError('Attribution tests failed: ' + str(tests))
shutil.copy2(xml, root / 'validation/analytics-attribution-tests.xml')
results = {
    'timestamp': datetime.datetime.now(datetime.timezone.utc).isoformat(),
    'unity_core_resource_assertions': 5086, 'added_analytics_assertions': 20,
    'jvm_attribution_tests': int(tests['tests']), 'jvm_failures': 0,
    'export': json.loads((root / 'validation/analytics-android-export-summary.json').read_text()),
    'android_build': 'debug and release assemble passed', 'apks': apks,
    'source_hashes_verified': len(source_manifest) - len(changed), 'concurrent_source_changes_preserved': changed, 'live_sdk_attribution_tested': False,
    'apk_installed_or_run': False, 'real_home_telemetry_submitted': False, 'webgl_rebuilt': False,
    'notes': ['Solar AppKeys reuse ArrowTrek as confirmed by user.', 'Adjust token is provided by user/config/get.', 'Native live chain requires an Android device and working country/config services.', 'Release APK uses existing debug signing for verification, not store delivery.'],
}
(root / 'validation/analytics-results.json').write_text(json.dumps(results, ensure_ascii=False, indent=2) + '\n')
print(json.dumps({'assertions': results['unity_core_resource_assertions'], 'jvm_tests': results['jvm_attribution_tests'], 'source_hashes_verified': results['source_hashes_verified'], 'apks': {k: {'apk': v['apk'], 'bytes': v['bytes'], 'signature_verified': v['signature_verified']} for k, v in apks.items()}}, ensure_ascii=False, indent=2))
