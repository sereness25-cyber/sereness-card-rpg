// 戦闘をUnityなしで何百回も回して、エラーが出ないか確かめるテスト（dotnet run --project tools/battle-sim）
using System;using System.Linq;using Sereness;
class P{static void Main(){Db.Load();int wins=0,loses=0,errs=0;
for(int r=0;r<300;r++){foreach(var id in new[]{"eri","ana","p01","liz","lum","stella"}){Party.Get(id);} 
 var mem=new[]{new[]{"eri","ana","p01"},new[]{"liz","lum","stella"}}[r%2];Party.Members=mem.ToList();
 if(r%50==0) foreach(var id in mem){var c=Party.Get(id);while(c.lv<(r/50)*150+1)Party.LvUp(id);c.sm.Clear();foreach(var s in c.Def.skills)c.sm[s.id]=100;}
 Party.HealAll();var b=Battle.Start(r%Db.Areas.Count,new string[]{null,"strong","boss"}[r%3]);
 try{for(int t=0;t<400&&(b.phase=="pick"||b.phase=="run");t++){if(b.phase=="pick"){ // ランダムに選ぶ
   for(int i=0;i<b.allies.Count;i++){if(!b.allies[i].Alive)continue;var L=Party.Skills(b.allies[i].id).Where(s=>s.ki<=b.allies[i].ki).ToList();int k=UnityEngine.Random.Range(0,6);
    if(k<2&&L.Count>0)b.Choose(i,"技",L[UnityEngine.Random.Range(0,L.Count)],UnityEngine.Random.Range(0,3));else b.Choose(i,new[]{"攻","気","防","薬","攻","攻"}[k]);}
   if(r%7==0){b.pick.Clear();b.AutoPick();}b.Go();}else b.Step();}
 if(b.phase=="win")wins++;else if(b.phase=="lose")loses++;}catch(Exception e){errs++;if(errs<4)Console.WriteLine(e);}}
Console.WriteLine($"win {wins} lose {loses} err {errs}");var c0=Party.Get("eri");Console.WriteLine($"eri lv {c0.lv} skills {Party.Skills("eri").Count}");}}
