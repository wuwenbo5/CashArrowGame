from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np, os, math

ROOT='/Users/wuwenbo/work/decompilerSkill/ArrowCash_WithdrawGame/ArrowCashReplica'
OUT=os.path.join(ROOT,'docs/design/withdraw-back')
os.makedirs(OUT,exist_ok=True)

TOP=(0.50,0.38,0.94)       # #8061F0  same as the current Support button top
BOTTOM=(0.30,0.21,0.73)    # #4D36BA  same as the current Support button bottom
EDGE=(0.82,0.76,1.00)      # #D1C2FF  same as the current Support inner edge
PRESS_TOP=(0.56,0.45,1.00)
PRESS_BOTTOM=(0.36,0.27,0.82)

def render_back(s=3, pressed=False, chevron=True):
    """Render the 108x108 design at s x resolution. Returns Png RGBA."""
    w=h=108*s
    top, bottom = (np.array(PRESS_TOP if pressed else TOP), np.array(PRESS_BOTTOM if pressed else BOTTOM))
    edge=np.array(EDGE)
    ys,xs=np.mgrid[0:h,0:w].astype(np.float32)
    X=(xs+.5)/s; Y=(ys+.5)/s
    hw=hh=54.0; r=36.0
    dx=np.abs(X-hw)-(hw-r); dy=np.abs(Y-hh)-(hh-r)
    d=np.sqrt(np.maximum(dx,0)**2+np.maximum(dy,0)**2)+np.minimum(np.maximum(dx,dy),0)-r
    a=np.clip(.5-d*s,0,1)
    t=np.clip(Y/108.0,0,1)[...,None]
    c=top[None,None,:]*(1-t)+bottom[None,None,:]*t
    k=np.clip((-d-1.0)/3.0,0,1)[...,None]
    c=edge[None,None,:]*(1-k)+c*k
    rgba=np.concatenate([c,np.zeros((h,w,1))],axis=2)
    rgba[...,3]=a
    img=Image.fromarray((np.clip(rgba,0,1)*255).astype(np.uint8),'RGBA')
    if chevron:
        layer=Image.new('L',(w,h),0); dr=ImageDraw.Draw(layer)
        pts=[(66*s,29*s),(41*s,54*s),(66*s,79*s)]
        lw=int(round(6.5*s))
        dr.line(pts,fill=255,width=lw,joint='curve')
        rr=lw/2.0
        for (px,py) in pts:
            dr.ellipse((px-rr,py-rr,px+rr,py+rr),fill=255)
        white=Image.new('RGBA',(w,h),(255,255,255,255)); white.putalpha(layer)
        img=Image.alpha_composite(img,white)
    return img

for name, pressed in [('default',False),('pressed',True)]:
    big=render_back(3,pressed)
    big.save(os.path.join(OUT,'back-button-%s@3x.png'%name))
    big.resize((108,108),Image.LANCZOS).save(os.path.join(OUT,'back-button-%s.png'%name))

# Icon-only arrow (for reuse on other back stops) 96x96 transparent, 2x/3x white chevron
icon=Image.new('RGBA',(288,288),(0,0,0,0)); dr=ImageDraw.Draw(icon)
# design: 96x96, chevron at similar scale
pts=[(56*3,26*3),(32*3,48*3),(56*3,70*3)]
dr.line(pts,fill='white',width=int(6.5*3),joint='curve')
for (px,py) in pts:
    rr=int(6.5*3)/2; dr.ellipse((px-rr,py-rr,px+rr,py+rr),fill='white')
icon.resize((96,96),Image.LANCZOS).save(os.path.join(OUT,'back-arrow-icon.png'))

SVG_TMPL='''<svg xmlns="http://www.w3.org/2000/svg" width="108" height="108" viewBox="0 0 108 108">
  <defs>
    <linearGradient id="bg" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="{top}"/><stop offset="1" stop-color="{bottom}"/>
    </linearGradient>
  </defs>
  <rect x="0.8" y="0.8" width="106.4" height="106.4" rx="35.2" fill="url(#bg)" stroke="#D1C2FF" stroke-width="1.6"/>
  <path d="M66 29 L41 54 L66 79" fill="none" stroke="#FFFFFF" stroke-width="6.5" stroke-linecap="round" stroke-linejoin="round"/>
</svg>
'''
def hx(rgb): return '#%02X%02X%02X'%tuple(int(round(x*255)) for x in rgb)
open(os.path.join(OUT,'back-button-default.svg'),'w').write(SVG_TMPL.format(top=hx(TOP),bottom=hx(BOTTOM)))
open(os.path.join(OUT,'back-button-pressed.svg'),'w').write(SVG_TMPL.format(top=hx(PRESS_TOP),bottom=hx(PRESS_BOTTOM)))

# ---- actual screenshot-based header before / after ----
src=Image.open(os.path.join(ROOT,'validation/withdraw-v2/01-withdraw-page.png')).convert('RGBA')
# The WebGL canvas starts at y=78 in this 540x1113 page; the Withdrawal header is 180 design units = 90 px.
before=src.crop((0,78,540,168)).resize((1080,180),Image.LANCZOS)
before.save(os.path.join(OUT,'withdraw-header-before.png'))

after=before.copy()
# erase the old pink btn_return (inside x=24..132,y=36..144 after scaling)
cover=Image.new('RGBA',(160,150),(57,45,146,255))
after.paste(cover,(0,16))
btn_big=render_back(3,False).resize((324,324),Image.LANCZOS).resize((108,108),Image.LANCZOS)
btn=render_back(4,False).resize((108,108),Image.LANCZOS)
after.alpha_composite(btn,(24,36))
after.save(os.path.join(OUT,'withdraw-header-after.png'))

# full page after: replace header strip inside original 540x1113 then 2x for presentation
page=src.copy()
page.alpha_composite(after.resize((540,90),Image.LANCZOS),(0,78))
page.save(os.path.join(OUT,'withdraw-page-after-540.png'))
page.resize((1080,2226),Image.LANCZOS).save(os.path.join(OUT,'withdraw-page-after.png'))

# compare strip: before / after at 1080x180 each stacked with labels space
W=1600; H=760
sheet=Image.new('RGBA',(W,H),(20,18,30,255))
d=ImageDraw.Draw(sheet)
f_zh='/System/Library/Fonts/Hiragino Sans GB.ttc'
f_ui=os.path.join(ROOT,'Assets/Resources/Recovery/OriginalFont.ttf')
def font(path,size,index=0): return ImageFont.truetype(path,size,index=index)
d.text((64,42),'WITHDRAWAL  ·  BACK BUTTON',font=font(f_ui,44),fill=(255,255,255,255))
d.text((64,104),'重新设计预览  /  Unity 1080×1920 参考坐标',font=font(f_zh,24),fill=(175,168,200,255))
# place two rows of header at 0.72 scale: 778x130
for i,(img,lab,col) in enumerate([(before,'BEFORE · 原粉色圆形按钮',(180,170,205,255)),(after,'AFTER · 紫晶圆角返回键',(130,245,180,255))]):
    y=166+i*260
    hi=img.resize((778,130),Image.LANCZOS)
    sheet.alpha_composite(hi,(64,y+34))
    d.text((64,y+4),lab,font=font(f_zh,23),fill=col)
# labels for the right side
d.text((900,166),'尺寸 108 × 108 · 圆角 36',font=font(f_zh,26),fill=(235,230,255,255))
d.text((900,208),'渐变 #8061F0 → #4D36BA',font=font(f_zh,22),fill=(190,183,215,255))
d.text((900,242),'内描边 #D1C2FF · 白色 chevron',font=font(f_zh,22),fill=(190,183,215,255))
d.text((900,308),'按压态：0.94 缩放 + 提亮 12%',font=font(f_zh,26),fill=(235,230,255,255))
d.text((900,350),'与右侧 Support 同高 · 同圆角 R36',font=font(f_zh,22),fill=(190,183,215,255))
d.text((900,384),'触控区保持 110×110（视觉108）',font=font(f_zh,22),fill=(190,183,215,255))
d.text((900,448),'调色',font=font(f_zh,24),fill=(190,183,215,255))
for j,c in enumerate([TOP,BOTTOM,EDGE]):
    x=900+j*170
    d.rounded_rectangle((x,490,x+118,540),radius=14,fill=tuple(int(v*255) for v in c)+(255,))
    d.text((x,548),hx(c),font=font(f_ui,20),fill=(210,203,230,255))
d.text((64,716),'设计素材：back-button-default.png / back-button-pressed.png / SVG。仅设计稿，未接入游戏代码。',font=font(f_zh,19),fill=(150,143,170,255))
sheet.save(os.path.join(OUT,'withdraw-back-design-sheet.png'))
print('done',OUT)
