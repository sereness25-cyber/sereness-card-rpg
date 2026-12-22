using System;using System.Linq;using Sereness;using Sereness.Tcg;
class P{static void Main(){Db.Load();int[] w=new int[3];int turns=0,errs=0;var reasons=new System.Collections.Generic.Dictionary<string,int>();
for(int r=0;r<200;r++){var th=new[]{"control","aggro","rush","equip","heal","support","magic"};var d0=Decks.Build(th[r%7]);var d1=Decks.Build(th[(r+3)%7]);
 if(d0.Count!=40||d1.Count!=40){Console.WriteLine("deck size "+d0.Count+" "+d1.Count);}
 var g=Game.New("A",d0,"B",d1);int steps=0;
 try{while(g.status=="playing"&&steps<5000){if(!Cpu.Step(g,g.cur))break;steps++;}}catch(Exception e){errs++;if(errs<3)Console.WriteLine(e);}
 if(g.status=="playing")w[2]++;else{w[g.winner]++;reasons[g.reason]=reasons.TryGetValue(g.reason,out var v)?v+1:1;}turns+=g.turn;}
Console.WriteLine($"A {w[0]} B {w[1]} 終わらず {w[2]} err {errs} 平均ターン {turns/200.0}");foreach(var kv in reasons)Console.WriteLine(kv.Key+" "+kv.Value);
var dk=Decks.Build("aggro");Console.WriteLine(string.Join(",",dk.GroupBy(x=>x).Select(g=>CardDef.Of(g.Key).name+"x"+g.Count()).Take(12)));}}
