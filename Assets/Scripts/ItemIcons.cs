using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        void Icon(string ic,float x,float y,float size)
        {
            var c=cx;c.save();c.translate(x,y);c.scale(size/32,size/32);
            const string GD="#e8c15a",W="#fbf6ea",K="#16161a",RD="#d23b3b",PU="#9b6cff",BL="#5aa9ff",GY="#b9b9c4";
            void C(float a,float b,float r,string f){c.beginPath();c.arc(a,b,r,0,7);c.fillStyle=f;c.fill();}
            void Path(float[] p){c.beginPath();c.moveTo(p[0],p[1]);for(int i=2;i<p.Length;i+=2)c.lineTo(p[i],p[i+1]);}
            void Ln(float[] p,string col,float w){Path(p);c.strokeStyle=col;c.lineWidth=w;c.stroke();}
            void Pg(float[] p,string f){Path(p);c.closePath();c.fillStyle=f;c.fill();}
            void Rc(float a,float b,float w,float h,string f){c.fillStyle=f;c.fillRect(a,b,w,h);}
            void St(float a,float b,float r){Pg(new float[]{a,b-r,a+r*.3f,b-r*.3f,a+r,b,a+r*.3f,b+r*.3f,a,b+r,a-r*.3f,b+r*.3f,a-r,b,a-r*.3f,b-r*.3f},GD);}
            const string Brass="#946036",Glint="#fff1ac",Iron="#48435c",Ruby="#9a133b";
            void Face(string color,params float[] points) => Pg(points,color);
            void Edge(string color,float width,params float[] points) => Ln(points,color,width);
            void Oval(float a,float b,float rx,float ry,string color) {
                c.beginPath();c.ellipse(a,b,rx,ry,0,0,7);c.fillStyle=color;c.fill();
            }
            void Jewel(float a,float b,float r,string color) {
                Face(K,a,b-r-1,a+r+1,b,a,b+r+1,a-r-1,b);
                Face(color,a,b-r,a+r,b,a,b+r,a-r,b);
                Face("#ffffff99",a-r,b,a,b-r,a,b);
                Face("#260b394d",a+r,b,a,b+r,a,b);
            }
            void Orb(float a,float b,float r,string color) {
                C(a,b,r,K);C(a,b,r-.9f,color);C(a,b,r-.9f,"#1e092d66");
                C(a-r*.14f,b-r*.15f,r*.74f,color);
                C(a-r*.31f,b-r*.34f,r*.21f,W);
            }
            switch(ic){
            case "hoof":
                Face(K,-10,-14,8,-14,10,-4,15,7,10,14,-12,14,-15,8,-9,-4);
                Face(Brass,-9,-13,7,-13,8,-4,-8,-4);Rc(-10,-8,20,4,GD);
                Face(Iron,-8,-3,8,-3,13,7,9,12,2,12,0,3,-2,12,-11,12,-13,8);
                Face(GY,-8,-3,-3,-3,-7,9,-12,8);Edge("#ff7836",2,-11,11,-3,11,0,4,3,11,10,11);
                Jewel(0,-6,3,RD);break;
            case "horn":
                Face(K,-13,8,-12,-1,-7,-9,2,-14,15,-15,6,-8,3,-2,5,5,10,10,3,15,-6,14);
                Face("#be875c",-12,7,-11,-1,-6,-8,2,-13,13,-14,5,-8,1,-2,3,6,8,10,3,13,-6,12);
                Face(Glint,-12,7,-11,-1,-6,-8,2,-13,13,-14,1,-10,-6,-2,-7,7);
                Edge(Brass,2,-7,-7,-2,-4,3,-4);Edge(Brass,2,-11,-1,-5,2,2,2);
                Edge(GD,3,-12,7,-5,10,5,8);Jewel(-4,10,3,RD);break;
            case "ember":
                Face("#771336",-13,6,-10,-6,-6,0,1,-16,5,-5,11,-10,13,5,7,13,-4,15);
                Face("#f3461c",-11,6,-9,-2,-6,4,1,-12,4,-1,10,-6,11,5,5,12,-4,13);
                Face("#ffb627",-7,7,-3,1,0,4,4,-5,7,6,3,12,-4,11);
                Jewel(0,6,5,"#fff896");St(-10,-10,2.5f);St(9,-13,2);break;
            case "wing":
                Face(K,-15,12,-10,0,-3,-7,15,-15,12,-6,7,-2,12,-3,6,6,1,6,4,9,-6,14);
                Face("#6a274d",-13,11,-9,0,-2,-6,13,-13,10,-6,2,0,10,-1,5,5,-2,6,2,9,-6,12);
                Face("#e65460",-13,11,-9,0,-2,-6,13,-13,-2,-3);
                Edge("#ffad88",1.7f,-12,8,-8,0,-2,-6,12,-12);
                Edge(RD,2,-10,9,-3,2,7,0);Edge(RD,2,-8,11,-3,8,1,8);
                Jewel(-9,9,4,GD);break;
            case "fang":
                Face(K,-10,-13,6,-15,12,-9,10,1,4,10,-9,16,-4,5,-5,-3,-12,-7);
                Face("#cfa07c",-9,-12,5,-14,11,-8,9,1,3,9,-7,14,-2,5,-4,-4,-10,-8);
                Face(W,-8,-10,3,-11,5,-3,2,6,-7,14,-2,5,-4,-4);
                Edge(Brass,4,-10,-7,-2,-5,10,-9);Edge(GD,2,-10,-8,-2,-6,10,-10);
                Jewel(0,-7,3,RD);C(-10,9,2,RD);break;
            case "tail":
                c.beginPath();c.moveTo(-13,-10);c.bezierCurveTo(-6,-7,-16,13,0,12);
                c.bezierCurveTo(13,12,14,-2,6,-5);c.strokeStyle=K;c.lineWidth=7;c.stroke();
                c.strokeStyle=Ruby;c.lineWidth=5;c.stroke();c.strokeStyle="#ff7065";c.lineWidth=1.4f;c.stroke();
                Face(K,-4,-14,13,-12,6,-6,3,1);Face(RD,-3,-13,11,-11,5,-6,3,-1);
                Face("#ffae78",-3,-13,11,-11,5,-8);Edge(GD,2,-13,4,-7,2);break;
            case "chalice":
                Face(K,-12,-10,12,-10,10,0,4,6,4,9,10,12,10,15,-10,15,-10,12,-4,9,-4,6,-10,0);
                Face(Brass,-11,-10,11,-10,9,0,2,5,2,10,9,13,-9,13,-2,10,-2,5,-9,0);
                Face(GD,-10,-9,3,-9,0,4,-7,0);
                Face(Glint,-8,-8,-5,-8,-3,1,-6,-1);
                Oval(0,-10,12,4.5f,K);Oval(0,-10,11,3.6f,GD);Oval(0,-10,9,2.4f,Ruby);
                Oval(-3,-10,4,1,"#ff6176");Edge(Glint,1.5f,-7,12,0,10,5,12);
                Jewel(0,1,3.4f,"#ff3157");Rc(6,-9,2,6,Ruby);C(7,-3,1.5f,RD);
                break;
            case "die13":
                Face(K,-15,-9,0,-16,15,-9,15,8,0,16,-15,8);
                Face(Brass,-14,-8,0,-14,14,-8,14,7,0,14,-14,7);
                Face(Glint,-14,-8,0,-14,14,-8,0,-2);
                Face("#64314a",0,-2,14,-8,14,7,0,14);
                Face("#ecbe79",-14,-8,0,-2,0,14,-14,7);
                Face(Ruby,-4,-8,0,-10,4,-8,0,-6);
                Edge(K,2.4f,-11,-1,-7,-2,-7,8);Edge(K,2,-11,6,-4,9);
                Edge(Glint,2.1f,3,0,11,-4,11,6,3,10);Edge(Glint,2.1f,5,4,11,1);
                break;
            case "twins":
                for(int i=0;i<2;i++) {
                    c.save();c.translate(i==0?-6:6,i==0?-2:2);c.rotate(i==0?-.14f:.14f);
                    Face(K,-7,11,-7,-7,-3,-12,3,-12,7,-7,7,11);
                    Face(Iron,-6,10,-6,-7,-3,-11,3,-11,6,-7,6,10);
                    Face(i==0?"#9998b4":"#d2c8b6",-6,9,-6,-7,-3,-10,2,-10,4,-7,4,9);
                    Edge(W,1,-5,5,-5,-7,-2,-10);
                    Rc(-2,-6,2.5f,11,K);Rc(-4.5f,-3,7.5f,2.5f,K);
                    Rc(-7,8,14,3,K);Rc(-6,8,11,1,GD);c.restore();
                }
                Jewel(0,7,3,PU);break;
            case "saw":
                Face(K,-12,-4,12,-13,15,-4,12,1,9,-1,6,4,3,2,0,7,-3,5,-6,10,-12,6);Face(GY,-11,-3,11,-12,14,-4,12,-1,9,-3,6,2,3,0,0,5,-3,3,-6,8,-11,5);Edge(W,2,-9,-2,11,-10);Rc(-15,-5,7,15,Brass);Rc(-14,-4,2,12,GD);C(-11,1,1.5f,K);break;
            case "wand3":
                Edge(K,5,-12,13,3,-2);Edge(Brass,3,-12,13,3,-2);Edge(GD,2,-6,-10,3,-2,13,-4);Edge(GD,2,3,-2,3,-13);Jewel(3,-2,3,PU);Jewel(-6,-10,4,RD);Jewel(3,-12,4,BL);Jewel(12,-4,4,GD);break;
            case "ball":
                Orb(0,0,14,"#e83650");Edge(Glint,1.5f,-11,4,-5,7,2,7,8,4,12,-2);St(6,-6,3);break;
            case "sword":
                Edge(K,6,-13,13,-5,5);Edge(Brass,3,-13,13,-5,5);Face(K,-9,3,6,-12,15,-15,12,-6,-3,9);Face(GY,-8,3,6,-11,14,-14,11,-6,-3,8);Face(W,-8,3,6,-11,14,-14,-6,6);Edge(Brass,4,-13,1,-1,13);Edge(GD,2,-13,0,0,13);Jewel(-7,7,3,RD);C(-13,13,2,GD);break;
            case "target":
                C(0,0,14,K);C(0,0,12.5f,Ruby);C(0,0,9,W);C(0,0,6,RD);C(0,0,3,Glint);for(int i=0;i<4;i++){c.rotate(Mathf.PI/2);Face(K,-2,-16,2,-16,0,-6);Edge(GD,1,0,-15,0,-9);}break;
            case "boomerang":
                Face(K,-15,12,-9,-9,-5,-13,15,-15,11,-8,-3,-4,-8,10);Face(Brass,-14,11,-8,-9,-5,-12,13,-14,10,-9,-4,-5,-9,9);Edge(GD,2,-12,7,-7,-9,-4,-11,10,-12);Jewel(-5,-8,3,BL);Edge(Glint,2,-12,2,-8,4);Edge(Glint,2,6,-13,5,-8);break;
  case "ghost":c.globalAlpha=.75f;c.beginPath();c.arc(0,-3,11,Mathf.PI,0);c.lineTo(11,13);c.lineTo(6,9);c.lineTo(2,13);c.lineTo(-2,9);c.lineTo(-6,13);c.lineTo(-11,9);c.closePath();c.fillStyle=W;c.fill();c.globalAlpha=1;C(-4,-3,2.2f,K);C(4,-3,2.2f,K);break;
            case "weight":
                Rc(-14,-3,28,6,K);Rc(-13,-2,26,2,GY);for(int i=-1;i<=1;i+=2){float a=i*10;Rc(a-4,-12,8,24,K);Rc(a-3,-11,6,20,Iron);Rc(a-3,-10,2,17,GY);Rc(a-3,6,6,2,Brass);Rc(i*14-1,-7,2,14,GD);}break;
            case "dart":
                Edge(K,4,-11,11,10,-10);Edge(Glint,2,-11,11,10,-10);Face(K,0,-8,15,-15,9,0,6,-6);Face(GY,3,-8,14,-14,9,-3,7,-7);Face(W,3,-8,14,-14,7,-7);Face(Ruby,-4,4,-11,3,-16,9,-11,11,-9,16,-3,11);Edge(RD,3,-13,13,-5,5);Jewel(-4,4,2,GD);break;
  case "hat":Rc(-15,7,30,4,K);Rc(-10,-9,20,17,K);Rc(-10,3,20,3,RD);C(7,-12,5,W);Pg(new float[]{11,-13,15,-12,11,-10},"#f39c4a");C(8,-13,1,K);break;
            case "mirror":
                Edge(K,6,0,6,0,15);Edge(GD,3,0,6,0,15);Oval(0,-3,11,13,K);Oval(0,-3,10,12,Brass);Oval(-.5f,-4,9,11,GD);Oval(0,-3,7.5f,9.5f,Iron);Oval(0,-3,6.5f,8.5f,BL);Edge(W,2,-5,-2,1,-9);Edge("#fff9",1.5f,-3,3,5,-5);Jewel(0,8,3,RD);break;
            case "orbit":
                c.beginPath();c.ellipse(0,0,14,7,-.4f,0,7);c.strokeStyle=GD;c.lineWidth=1.5f;c.stroke();Orb(-9,6,6,RD);Orb(9,-5,6,BL);Orb(-2,-9,5,GD);break;
            case "lightning":
                Face(K,3,-16,-12,3,-3,3,-6,16,12,-5,3,-5,7,-16);Face(GD,3,-15,-10,2,-1,2,-4,14,10,-4,1,-4,5,-15);Face(Glint,3,-15,-10,2,0,-1);Face("#fa7b31",10,-4,-4,14,2,0);St(-8,-9,3);St(9,8,3);break;
  case "flame":c.beginPath();c.moveTo(0,-15);c.bezierCurveTo(10,-4,12,4,8,10);c.quadraticCurveTo(0,17,-8,10);c.bezierCurveTo(-12,4,-6,-2,0,-15);c.fillStyle="#ff7a2f";c.fill();c.beginPath();c.moveTo(0,-4);c.quadraticCurveTo(6,4,3,10);c.quadraticCurveTo(0,13,-3,10);c.quadraticCurveTo(-5,4,0,-4);c.fillStyle="#ffd166";c.fill();break;
  case "hypno":Ln(new float[]{0,-15,0,-4},GY,1.5f);c.beginPath();for(float a=0;a<14;a+=.3f){float r=a*.75f;c.lineTo(Mathf.Cos(a)*r,4+Mathf.Sin(a)*r);}c.strokeStyle=PU;c.lineWidth=2.2f;c.stroke();break;
  case "firework":for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Ln(new float[]{Mathf.Cos(a)*4,Mathf.Sin(a)*4-2,Mathf.Cos(a)*13,Mathf.Sin(a)*13-2},new string[]{"#ffd166",RD,BL,"#45d07a"}[i%4],2.5f);}C(0,-2,3,"#fff");break;
  case "smoke":C(-6,-6,6,"#777a");C(4,-9,5,"#999a");C(0,5,10,"#3a3a44");Ln(new float[]{6,-3,10,-9},"#c88a3a",2);C(11,-10,2.5f,"#ffd166");break;
            case "eye":
                Face(K,-16,0,-8,-8,0,-11,8,-8,16,0,8,8,0,11,-8,8);
                Face(Glint,-14,0,-7,-6,0,-8,7,-6,14,0,7,6,0,8,-7,6);
                C(0,0,8,Ruby);C(0,0,6,"#ff692c");Face(K,0,-7,3,0,0,7,-3,0);
                C(-3,-3,1.6f,W);St(0,-13,3);break;
            case "monocle":
                Edge(Brass,2.5f,5,4,11,8,8,13,13,15);C(-2,-2,12,K);C(-2,-2,11,GD);C(-2,-2,9,Iron);C(-2,-2,8,"#479ac9");Edge(W,2,-8,-2,-2,-8);Edge("#fff9",1,-6,2,2,-6);Jewel(7,5,2,RD);break;
            case "contract":
                Rc(-11,-14,22,28,K);Rc(-10,-13,20,26,"#dfb578");Rc(-9,-11,16,21,"#ffe8bd");Rc(-13,-14,26,3,Brass);Rc(-13,11,26,3,Brass);Rc(-12,-14,24,1,Glint);for(int i=0;i<3;i++)Rc(-7,-8+i*4,13-i*2,1.5f,Brass);Face(Ruby,2,6,10,5,12,15,7,12,4,15);Orb(6,5,5,RD);St(6,5,2);break;
  case "vip":Pg(new float[]{-14,6,-14,-6,-7,0,0,-11,7,0,14,-6,14,6},GD);Rc(-14,6,28,6,GD);c.fillStyle=K;c.font="900 8px sans-serif";c.textAlign="center";c.textBaseline="middle";c.fillText("VIP",0,9);C(0,-11,2,RD);break;
            case "amulet":
                Edge(K,3,-11,-14,0,-2,11,-14);Edge(GD,1.6f,-11,-14,0,-2,11,-14);Face(K,-12,0,0,-7,12,0,9,9,0,16,-9,9);Face(Brass,-10,0,0,-5,10,0,8,8,0,14,-8,8);Face(GD,-10,0,0,-5,0,14,-8,8);Jewel(0,4,7,"#38caff");St(-7,-1,3);break;
            case "cups":
                for(int i=-1;i<=1;i++){float a=i*10;Face(K,a-5,8,a+5,8,a+4,-9,a-4,-9);Face(Ruby,a-4,7,a+4,7,a+3,-8,a-3,-8);Face("#ff5568",a-3,6,a,6,a-1,-7,a-2,-7);Rc(a-4,4,8,2,GD);Oval(a,-8,3.5f,1.5f,Glint);}Orb(0,11,4,W);break;
  case "chips":for(int i=0;i<4;i++){float yy=8-i*5;c.beginPath();c.ellipse(0,yy,12,5,0,0,7);c.fillStyle=new string[]{RD,K,GD,BL}[i];c.fill();c.strokeStyle="#fff8";c.lineWidth=1;c.setLineDash(3,3);c.stroke();c.setLineDash();}break;
            case "crystal":
                Face(K,-12,15,-9,7,9,7,12,15);Face(Brass,-10,14,-7,7,7,7,10,14);Orb(0,-3,12,PU);Edge(GD,2,-11,3,-7,9,7,9,11,3);Rc(-9,12,18,1,Glint);St(4,-5,4);Jewel(0,9,3,BL);break;
  case "storm":Ln(new float[]{-13,-12,13,-12},"#dde",3.5f);Ln(new float[]{-9,-6,10,-6},"#ccd",3);Ln(new float[]{-5,0,7,0},"#bbc",2.5f);Ln(new float[]{-2,6,4,6},"#aab",2);Ln(new float[]{0,11,2,11},"#99a",2);break;
            case "box":
                Face(K,-14,-10,8,-14,15,-8,15,10,-6,15,-14,10);Face(Iron,-13,-9,-5,-4,-5,14,-13,9);Face("#6d38b6",-5,-4,14,-8,14,9,-5,14);Face(PU,-13,-9,7,-13,14,-8,-5,-4);Edge(GD,2,-13,-4,-5,1,14,-3);Edge(Glint,1.5f,-5,13,-5,-4,13,-8);Jewel(4,3,4,GD);break;
            case "lock":
                c.beginPath();c.arc(0,-5,7,Mathf.PI,0);c.strokeStyle=K;c.lineWidth=6;c.stroke();c.strokeStyle=GY;c.lineWidth=3;c.stroke();Face(K,-12,-6,12,-6,12,9,7,14,-7,14,-12,9);Face(Brass,-11,-5,11,-5,11,8,6,13,-6,13,-11,8);Face(GD,-10,-4,9,-4,9,7,5,11,-6,11,-10,7);Rc(-10,-4,19,2,Glint);C(0,2,3,K);Face(K,-1,3,1,3,3,9,-3,9);C(-7,3,1,W);C(7,3,1,W);break;
  case "clone":c.globalAlpha=.45f;C(6,-8,5,PU);Pg(new float[]{-1,12,13,12,10,-1,2,-1},PU);c.globalAlpha=1;C(-4,-6,5,W);Pg(new float[]{-11,14,3,14,0,1,-8,1},W);break;
  case "dove":c.beginPath();c.ellipse(-1,3,11,7,-.2f,0,7);c.fillStyle=W;c.fill();Pg(new float[]{-4,0,6,-13,9,-2},"#e6e6ee");C(9,-1,4.5f,W);Pg(new float[]{13,-2,17,-1,13,1},"#f39c4a");C(10,-2,1,K);Pg(new float[]{-11,4,-17,0,-16,8},W);break;
  default:C(0,0,10,GD);break;
            }
            c.restore();
        }
    }
}
