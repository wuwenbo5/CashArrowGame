"""Verify this local test artifact without installing or launching a device."""
import pathlib,subprocess,json,hashlib,zipfile,struct,re
R=pathlib.Path(__file__).resolve().parents[1];P=R/'output/1.0.15/ArrowLogic-1.0.15-test.apk';E=R/'validation/android-1.0.15';E.mkdir(exist_ok=True)
BT=pathlib.Path('/Users/wuwenbo/Library/Android/SDK/build-tools/36.0.0')
def run(name,args):
 p=subprocess.run(args,capture_output=True,text=True);(E/(name+'.txt')).write_text(p.stdout+p.stderr);assert p.returncode==0,(name,p.returncode);return p.stdout
cert=run('signature',[str(BT/'apksigner'),'verify','--verbose','--print-certs',str(P)])
badging=run('badging',[str(BT/'aapt2'),'dump','badging',str(P)])
run('alignment',[str(BT/'zipalign'),'-c','-P','16','-v','4',str(P)])
run('resources',[str(BT/'aapt2'),'dump','resources',str(P)])
checks={
 'vibration_permission':"uses-permission: name='android.permission.VIBRATE'" in badging,
 'signature_v2':'v2): true' in cert,
 'debug_certificate':'CN=Android Debug' in cert,
 'package_and_version':"name='local.arrowlogic.replica' versionCode='16' versionName='1.0.15'" in badging,
 'sdk':"minSdkVersion:'24'" in badging and "targetSdkVersion:'36'" in badging,
 'arm64':"native-code: 'arm64-v8a'" in badging,
 'development_labeled':'application-debuggable' in badging,
}
with zipfile.ZipFile(P) as z:
 names=z.namelist();libs=[n for n in names if n.startswith('lib/') and n.endswith('.so')];checks['only_arm64_libraries']=bool(libs) and all(n.startswith('lib/arm64-v8a/') for n in libs)
 checks['il2cpp_elf']=struct.unpack_from('<H',z.read('lib/arm64-v8a/libil2cpp.so'),18)[0]==183
 checks['metadata']='assets/bin/Data/Managed/Metadata/global-metadata.dat' in names
 icons=[]
 for n in names:
  if n.endswith('/app_icon.png'):
   b=z.read(n);w,h=struct.unpack_from('>II',b,16);icons.append(dict(path=n,width=w,height=h,sha256=hashlib.sha256(b).hexdigest()))
   if 'xxxhdpi' in n:(E/'launcher-in-apk.png').write_bytes(b)
 checks['launcher_densities']=sorted(x['width'] for x in icons)==[36,48,72,96,144,192]
source=R.parent/'base-analysis-20261130/analysis/levels';checks['100_levels_identical']=all((source/f'Level_{n}.json').read_bytes()==(R/f'Assets/Resources/Recovery/Levels/Level_{n}.json').read_bytes() for n in range(1,101))
result=dict(artifact=str(P),bytes=P.stat().st_size,sha256=hashlib.sha256(P.read_bytes()).hexdigest(),signature='Android debug; not fixed release key',certificate_sha256=re.search(r'certificate SHA-256 digest: (\w+)',cert)[1],checks=checks,passed=sum(checks.values()),total=len(checks),icons=icons,device_installed=False,android_runtime_verified=False)
(E/'verification.json').write_text(json.dumps(result,indent=2));(P.parent/'build-info.json').write_text(json.dumps(result,indent=2));print(json.dumps({k:v for k,v in result.items() if k!='icons'},indent=2));assert all(checks.values())
