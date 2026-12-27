using UnityEngine;using UnityEngine.UI;using UnityEngine.EventSystems;using UnityEngine.InputSystem.UI;using System;
public sealed class HomeDeskCanvas:MonoBehaviour{
 Canvas canvas;InputField writing;Text heading,status;Font font;Transform paper;GameObject localInput;Action<string> edit;Action<int> page;Action finish;Button prev,next,save;
 public bool Visible=>canvas&&canvas.gameObject.activeSelf;public string Written=>writing?writing.text:"";
 static Color C(float x,float y,float z)=>new Color(x,y,z,1);RectTransform Box(string n,Transform parent,Vector2 min,Vector2 max,Vector2 padMin,Vector2 padMax){var g=new GameObject(n,typeof(RectTransform));var r=g.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=padMin;r.offsetMax=padMax;return r;}
 Image Face(RectTransform t,Color c){var i=t.gameObject.AddComponent<Image>();i.color=c;return i;}
 Text Label(string n,Transform root,string txt,int size,Color color,TextAnchor anchor,Vector2 lo,Vector2 hi){var r=Box(n,root,Vector2.zero,Vector2.one,lo,hi);var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=txt;t.color=color;t.alignment=anchor;t.raycastTarget=false;t.supportRichText=false;return t;}
 Button Btn(string label,float x,float width,Action fn){var r=Box(label,paper,new Vector2(0,0),new Vector2(0,0),new Vector2(x,19),new Vector2(x+width,54));var face=Face(r,C(.79f,.83f,.75f));var button=r.gameObject.AddComponent<Button>();button.targetGraphic=face;button.onClick.AddListener(()=>fn());Label("Type",r,label,15,C(.15f,.20f,.16f),TextAnchor.MiddleCenter,Vector2.zero,Vector2.zero);return button;}
 public void Open(Camera eye,string text,int index,bool readOnly,Action<string> mut,Action<int> turn,Action close){
 edit=mut;page=turn;finish=close;if(!canvas){font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},24);var node=new GameObject("Window desk · actual stationery",typeof(RectTransform));node.transform.SetParent(transform,false);canvas=node.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=eye;canvas.planeDistance=Mathf.Max(eye.nearClipPlane+.18f,.5f);canvas.sortingOrder=100;var sc=node.AddComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1280,720);sc.matchWidthOrHeight=.55f;node.AddComponent<GraphicRaycaster>();
 var p=Box("Cotton paper",node.transform,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-535,-180),new Vector2(-39,180));paper=p;Face(p,C(.93f,.90f,.82f));
 var stripe=Box("Cloth binding",p,Vector2.zero,Vector2.up,Vector2.zero,new Vector2(8,0));Face(stripe,C(.34f,.44f,.34f)).raycastTarget=false;
 heading=Label("Title",p,"",25,C(.17f,.24f,.19f),TextAnchor.UpperLeft,new Vector2(27,0),new Vector2(-17,-17));
 var leaf=Box("Writing area",p,Vector2.zero,Vector2.one,new Vector2(25,81),new Vector2(-24,-66));var leafFace=Face(leaf,C(.986f,.968f,.906f));writing=leaf.gameObject.AddComponent<InputField>();writing.targetGraphic=leafFace;writing.lineType=InputField.LineType.MultiLineNewline;writing.characterLimit=600;writing.textComponent=Label("Ink",leaf,"",18,C(.17f,.19f,.16f),TextAnchor.UpperLeft,new Vector2(12,9),new Vector2(-12,-9));writing.onValueChanged.AddListener(v=>edit?.Invoke(v));writing.customCaretColor=true;writing.caretColor=C(.18f,.22f,.17f);
 prev=Btn("上一页",26,85,()=>page?.Invoke(-1));next=Btn("下一页",120,85,()=>page?.Invoke(1));save=Btn("保存并合上",345,126,()=>finish?.Invoke());
 status=Label("Page mark",p,"",13,C(.37f,.40f,.32f),TextAnchor.LowerLeft,new Vector2(27,60),new Vector2(-15,-60));
 }
 if(!EventSystem.current){localInput=new GameObject("Desk input routing");localInput.AddComponent<EventSystem>();localInput.AddComponent<InputSystemUIInputModule>();}
 canvas.gameObject.SetActive(true);Set(text,index,readOnly);
 }
 public void Set(string value,int i,bool locked){if(!canvas)return;writing.SetTextWithoutNotify(value);writing.readOnly=locked;heading.text="窗边手帐　/　第 "+(i+1)+" 页";status.text=locked?"此存档版本暂不识别，原文已保护":"窗边小记　·　墨水手帐";prev.interactable=!locked&&i>0;next.interactable=!locked&&i<3;save.interactable=true;}
 public void Close(){if(canvas)canvas.gameObject.SetActive(false);if(localInput){Destroy(localInput);localInput=null;}}
 void OnDestroy(){if(canvas)Destroy(canvas.gameObject);if(localInput)Destroy(localInput);}
}
