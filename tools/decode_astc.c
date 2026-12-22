#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>
#include <stdint.h>
typedef struct { unsigned x,y,z,type; void **data; } Img;
int main(int n,char **v){
 if(n!=6)return 2;
 void *lib=dlopen(v[1],RTLD_NOW);if(!lib){fprintf(stderr,"%s",dlerror());return 3;}
 int(*init)(int,unsigned,unsigned,unsigned,float,unsigned,void*)=dlsym(lib,"astcenc_config_init");
 int(*alloc)(void*,unsigned,void**)=dlsym(lib,"astcenc_context_alloc");
 int(*dec)(void*,void*,size_t,Img*,void*,unsigned)=dlsym(lib,"astcenc_decompress_image");
 void(*fre)(void*)=dlsym(lib,"astcenc_context_free");
 unsigned w=atoi(v[3]),h=atoi(v[4]),block=atoi(v[5]);void *cfg=calloc(1,65536),*ctx=0;
 int rc=init(0,block,block,1,0,0,cfg);if(rc){fprintf(stderr,"init=%d",rc);return 4;}
 rc=alloc(cfg,1,&ctx);if(rc){fprintf(stderr,"alloc=%d",rc);return 5;}
 FILE *f=fopen(v[2],"rb");fseek(f,0,SEEK_END);long size=ftell(f);rewind(f);void *b=malloc(size);fread(b,1,size,f);fclose(f);
 void *pixels=calloc(w*h,4);void *layers[]={pixels};Img out={w,h,1,0,layers};unsigned swiz[]={0,1,2,3};
 rc=dec(ctx,b,size,&out,swiz,0);if(rc){fprintf(stderr,"decode=%d",rc);return 6;}
 fwrite(pixels,4,w*h,stdout);fre(ctx);return 0;
}
