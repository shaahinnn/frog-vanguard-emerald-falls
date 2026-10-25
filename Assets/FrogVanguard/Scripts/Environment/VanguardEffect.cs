using UnityEngine;
namespace EmeraldFalls
{
    public sealed class VanguardEffect : MonoBehaviour
    {
        public float duration=.35f, expansion=2;
        float elapsed;
        Vector3 initial;
        SpriteRenderer visual;
        Color color;
        void Awake(){initial=transform.localScale;visual=GetComponent<SpriteRenderer>();if(visual)color=visual.color;}
        void Update()
        {
            elapsed+=Time.deltaTime;float t=elapsed/duration;
            transform.localScale=initial*(1+t*expansion);
            if(visual)visual.color=new Color(color.r,color.g,color.b,color.a*(1-t));
            if(t>=1)Destroy(gameObject);
        }
        static Sprite ring,glow;
        static Sprite Make(bool outline)
        {
            var texture=new Texture2D(96,96,TextureFormat.RGBA32,false);
            var pixels=new Color[96*96];
            for(int y=0;y<96;y++)for(int x=0;x<96;x++)
            {
                float r=Vector2.Distance(new Vector2(x,y),new Vector2(47.5f,47.5f))/47.5f;
                float a=outline?Mathf.Clamp01(1-Mathf.Abs(r-.8f)*18):Mathf.Pow(Mathf.Clamp01(1-r),2);
                pixels[y*96+x]=new Color(1,1,1,a);
            }
            texture.SetPixels(pixels);texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;
            return Sprite.Create(texture,new Rect(0,0,96,96),new Vector2(.5f,.5f),96);
        }
        public static void Burst(Vector3 position,Color color,float size=1,bool outline=true,float duration=.35f)
        {
            if(!ring)ring=Make(true);if(!glow)glow=Make(false);
            var go=new GameObject("Ability feedback");go.transform.position=position;go.transform.localScale=Vector3.one*size;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=outline?ring:glow;sr.color=color;sr.sortingOrder=30;
            if(VanguardSession.Instance)sr.sharedMaterial=VanguardSession.Instance.config.worldMaterial;
            var effect=go.AddComponent<VanguardEffect>();effect.duration=duration;
        }
    }
}
