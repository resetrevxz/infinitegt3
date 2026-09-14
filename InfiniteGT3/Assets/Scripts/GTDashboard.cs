using UnityEngine;
using UnityEngine.UI;
namespace InfiniteGT {
public class GTDashboard:MonoBehaviour {
 public GTCar car;RectTransform needle;Text speedText,gearText,modeText,screenText;RectTransform rpmBar;Font font;
 void Start(){font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
 var main=Dial(new Vector3(-.36f,.80f,.174f),.193f,"RPM × 1000",true);gearText=Label(main,"1",new Vector2(0,-30),62,new Color(.87f,.89f,.79f));modeText=Label(main,"PDK",new Vector2(0,-95),25,new Color(.5f,.6f,.62f));
 var speed=Dial(new Vector3(-.59f,.80f,.174f),.128f,"KM/H",false);speedText=Label(speed,"000",new Vector2(0,0),104,new Color(.85f,.9f,.88f));
 var aux=Dial(new Vector3(-.13f,.80f,.174f),.128f,"SPORT",false);Label(aux,"90°",new Vector2(0,4),82,new Color(.83f,.87f,.85f));Label(aux,"OIL   /   WATER",new Vector2(0,-89),25,new Color(.45f,.56f,.58f));
 var display=new GameObject("Centre driving display",typeof(RectTransform),typeof(Canvas));display.transform.SetParent(transform,false);display.transform.localPosition=new Vector3(.38f,.735f,.110f);display.transform.localScale=Vector3.one*(.435f/512);display.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;var dr=display.GetComponent<RectTransform>();dr.sizeDelta=new Vector2(512,132);
 Label(dr,"I N F I N I T E   G T",new Vector2(0,43),17,new Color(.65f,.72f,.73f));
 screenText=Label(dr,"DRIVE",new Vector2(0,3),26,new Color(.88f,.91f,.87f));
 var bar=new GameObject("Engine load",typeof(RectTransform),typeof(Image));bar.transform.SetParent(dr,false);rpmBar=bar.GetComponent<RectTransform>();rpmBar.anchoredPosition=new Vector2(-205,-40);rpmBar.pivot=new Vector2(0,.5f);rpmBar.sizeDelta=new Vector2(20,3);bar.GetComponent<Image>().color=new Color(.8f,.15f,.07f);

 }
 RectTransform Dial(Vector3 pos,float size,string caption,bool tach){var go=new GameObject("Instrument "+caption,typeof(RectTransform),typeof(Canvas));go.transform.SetParent(transform,false);go.transform.localPosition=pos;go.transform.localScale=Vector3.one*(size/512);var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=car.driverCamera;var rect=go.GetComponent<RectTransform>();rect.sizeDelta=Vector2.one*512;
 var bg=new GameObject("Dial glass",typeof(RectTransform),typeof(Image));bg.transform.SetParent(go.transform,false);var br=bg.GetComponent<RectTransform>();br.sizeDelta=Vector2.one*512;var tex=new Texture2D(256,256,TextureFormat.RGBA32,false);var pixels=new Color32[256*256];for(int y=0;y<256;y++)for(int x=0;x<256;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(127.5f,127.5f));pixels[y*256+x]=d<126?new Color32(7,11,14,255):new Color32(0,0,0,0);}tex.SetPixels32(pixels);tex.Apply();bg.GetComponent<Image>().sprite=Sprite.Create(tex,new Rect(0,0,256,256),Vector2.one*.5f);bg.GetComponent<Image>().color=Color.white;
 Label(rect,caption,new Vector2(0,105),tach?25:32,new Color(.48f,.59f,.62f));
 if(tach){for(int i=0;i<=9;i++){float a=(-130+i*260f/9)*Mathf.Deg2Rad;var p=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*185;Label(rect,i.ToString(),p,39,i>=8?new Color(.85f,.14f,.06f):new Color(.72f,.78f,.76f));}
 for(int i=0;i<=45;i++){float a=(-130+i*260f/45);var tick=new GameObject("Tick",typeof(RectTransform),typeof(Image));tick.transform.SetParent(rect,false);var tr=tick.GetComponent<RectTransform>();tr.anchoredPosition=new Vector2(Mathf.Sin(a*Mathf.Deg2Rad),Mathf.Cos(a*Mathf.Deg2Rad))*225;tr.sizeDelta=new Vector2(i%5==0?5:2,i%5==0?20:10);tr.localRotation=Quaternion.Euler(0,0,-a);tick.GetComponent<Image>().color=i>=40?new Color(.8f,.08f,.03f):new Color(.65f,.72f,.73f);}
 var pointer=new GameObject("Tachometer needle",typeof(RectTransform),typeof(Image));pointer.transform.SetParent(rect,false);needle=pointer.GetComponent<RectTransform>();needle.sizeDelta=new Vector2(5,185);needle.pivot=new Vector2(.5f,.08f);pointer.GetComponent<Image>().color=new Color(.9f,.09f,.035f);
 }return rect;}
 Text Label(RectTransform parent,string value,Vector2 pos,int size,Color color){var go=new GameObject(value,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();r.sizeDelta=new Vector2(400,100);r.anchoredPosition=pos;var t=go.GetComponent<Text>();t.font=font;t.verticalOverflow=VerticalWrapMode.Overflow;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.text=value;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.color=color;return t;}
 void Update(){if(!needle)return;needle.localRotation=Quaternion.Euler(0,0,130-car.rpm/9000*260);gearText.text=car.gear==0?"R":car.gear.ToString();speedText.text=Mathf.RoundToInt(car.speed).ToString("000");modeText.text=car.automatic?"PDK":"MANUAL";if(screenText)screenText.text=(car.wet?"WET ROAD":"DRY ROAD")+"    /    "+(car.automatic?"AUTOMATIC":"MANUAL");if(rpmBar)rpmBar.sizeDelta=new Vector2(Mathf.Clamp01(car.rpm/9000)*410,3);}
}
}
