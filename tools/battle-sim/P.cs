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
Console.WriteLine($"win {wins} lose {loses} err {errs}");
 // ダンジョン：入る→扉を選ぶ→戦闘（オート）→ボスでクリア、を何回も
 {int clr=0,die=0,derr=0,doors=0,stuck=0;var kinds=new System.Collections.Generic.Dictionary<string,int>();
  foreach(var id in new[]{"eri","ana","p01"}){var c=Party.Get(id);while(c.lv<300)Party.LvUp(id);}Party.Members=new[]{"eri","ana","p01"}.ToList();
  for(int r=0;r<200;r++){int ai=r%Db.Areas.Count;Party.HealAll();var g=Dungeon.Enter(ai,r%3);
   try{for(int step=0;step<400;step++){var ds=g.Doors();if(ds.Count<1||ds.Count>3)throw new Exception("doors "+ds.Count);
     foreach(var d in ds){kinds[d.t]=kinds.TryGetValue(d.t,out var k)?k+1:1;if(g.CardImg(d,0)==null&&d.t!="secret"&&d.t!="lum")throw new Exception("img "+d.t);}
     doors++;var t=g.Choose(UnityEngine.Random.Range(0,ds.Count),out var bk);
     if(bk!=null){var b=Battle.Start(ai,bk=="rand"?null:bk,1,g);for(int q=0;q<600&&(b.phase=="pick"||b.phase=="run");q++){if(b.phase=="pick"){b.AutoPick();b.Go();}else b.Step();}
      if(b.phase=="lose"){die++;break;}if(b.phase!="win"){stuck++;break;}g.Drops(b);if(bk=="hidden")g.HiddenClear();
      if(bk=="boss"){g.Clear(out var un,out var fn);clr++;break;}}}
   }catch(Exception e){derr++;if(derr<4)Console.WriteLine(e);}}
  var rec=Dungeon.Rec(1);
  Console.WriteLine($"dungeon clear {clr} wipe {die} stuck {stuck} err {derr} doors {doors} gear {Party.Gear.Count} eq {Party.Eq.Values.Sum()} herb {Party.Herb}/{Party.HHerb}/{Party.Esc} rec1 first={rec.first} open={rec.open} laps={string.Join(",",rec.laps)}");
  Console.WriteLine(string.Join(" ",kinds.Select(kv=>kv.Key+":"+kv.Value)));
  var gs=Party.Gear.Values.GroupBy(x=>x.rar).Select(x=>x.Key+":"+x.Count());Console.WriteLine("rar "+string.Join(" ",gs));
  {int bad=0;for(int i=0;i<300;i++){var g1=Dungeon.BuyBox(1,3);var g2=Dungeon.BuyBox(2,3);if(Dungeon.RarIndex(g1.rar)<1||Dungeon.RarIndex(g2.rar)<2||g2.rar=="UR")bad++;}Console.WriteLine($"装備箱 300回×2 条件はずれ {bad}");}
  {// 装備・パッシブ
   var c=Party.Get("eri");var s0=Party.StatOf("eri");Party.Eq["mithril"]=1;Party.Equip("eri","w","mithril");var s1=Party.StatOf("eri");
   bool crit=Party.Pas("eri","crit");var ch=Party.EqChoices("ana","w").Any(e=>e.key=="mithril");
   Console.WriteLine($"装備 攻{s0.atk}→{s1.atk}（ミスリル+13×攻撃アップ） 会心(装備)={crit} アナの候補に残る={ch} パッシブ{Party.PasLearned("eri").Count}個 コスト{Party.PasUsed("eri")}/{c.pcap}");
   Party.Equip("eri","w",null);Console.WriteLine($"外すと 攻{Party.StatOf("eri").atk}");}
  {// 仲間の加入と会話
   int lizMeet=0,lumMeet=0,joinedN=0;Party.Joined=new[]{"eri","ana","p01"}.ToList();Party.Members=new[]{"eri","ana","p01"}.ToList();
   for(int r=0;r<60&&!(Party.Joined.Contains("liz")&&Party.Joined.Contains("lum")&&Party.Joined.Contains("stella"));r++){int ai=new[]{2,16,0,1}[r%4];Party.HealAll();var g=Dungeon.Enter(ai,0);
    for(int step=0;step<400;step++){var ds=g.Doors();int pick=ds.FindIndex(d=>d.t=="liz"||d.t=="lum");if(pick<0)pick=UnityEngine.Random.Range(0,ds.Count);
     var t=g.Choose(pick,out var bk);if(g.join=="liz"){lizMeet++;g.TempJoin("liz");}if(g.join=="lum"){lumMeet++;g.TempJoin("lum");bk="rand";}
     if(bk!=null){var b=Battle.Start(ai,bk=="rand"?null:bk,1,g);for(int q=0;q<600&&(b.phase=="pick"||b.phase=="run");q++){if(b.phase=="pick"){b.AutoPick();b.Go();}else b.Step();}
      if(b.phase!="win"){g.Leave();break;}if(bk=="boss"){g.Clear(out var un,out var fn);joinedN+=g.joined.Count;break;}}}
    if(Party.Members.Count>3||Party.Members.Distinct().Count()!=Party.Members.Count)Console.WriteLine("パーティがおかしい "+string.Join(",",Party.Members));}
   var stl=Party.Get("stella");Console.WriteLine($"出会い リゼット{lizMeet} ルミナ{lumMeet} 正式加入{joinedN} 仲間={string.Join(",",Party.Joined)} ステラLv{stl.lv}");
   int talks=0;var L=Talk.Check("kingdom");while(L!=null){talks++;L=Talk.Check("kingdom");}var e=Talk.Find("enter",3);Console.WriteLine($"ワールドの会話 {talks}件 時計塔に入ったとき={(e==null?"なし":e[0].who+"「"+e[0].text+"」")}");}
  {// セーブ → 消す → 読みこみ で元どおりになるか
   var dg0=Dungeon.Enter(2,1);dg0.f=1;dg0.room=2;dg0.lizTemp=true;Party.Get("eri").sm["shine"]=7;Party.Get("eri").eqW=Party.Gear.Keys.First();
   Save.Loaded=true;Save.Write(dg0);var a1=Save.ToJson(dg0);var lv=Party.Get("stella").lv;int gc=Party.Gear.Count;
   var keep=UnityEngine.PlayerPrefs.GetString("sereness.rpg");Save.Reset();UnityEngine.PlayerPrefs.SetString("sereness.rpg",keep);
   Console.WriteLine($"消したあと 仲間{Party.Joined.Count}人 装備{Party.Gear.Count}");
   var dg1=Save.Read();var a2=Save.ToJson(dg1);
   Console.WriteLine($"セーブ {a1.Length}文字 読みこみ後に同じ={a1==a2} ステラLv{lv}→{Party.Get("stella").lv} ランダム装備{gc}→{Party.Gear.Count} ダンジョン{dg1?.f+1}階 部屋{dg1?.room}");
   if(a1!=a2){for(int i=0;i<Math.Min(a1.Length,a2.Length);i++)if(a1[i]!=a2[i]){Console.WriteLine(a1.Substring(Math.Max(0,i-80),200));Console.WriteLine(a2.Substring(Math.Max(0,i-80),200));break;}}}
  {// 交代
   Party.Members=new[]{"eri","ana","p01"}.ToList();Party.HealAll();var b=Battle.Start(0,null);var bench=b.Bench;bool ok=b.Swap(1,bench[0]);bool twice=b.Swap(2,bench[1]);
   Console.WriteLine($"交代 控え{bench.Count}人 1回目={ok} 同じターン2回目={twice} 2番目={b.allies[1].name} パーティ={string.Join(",",Party.Members)}");
   for(int q=0;q<600&&(b.phase=="pick"||b.phase=="run");q++){if(b.phase=="pick"){if(!b.swapUsed&&b.Bench.Count>0)b.Swap(0,b.Bench[0]);b.AutoPick();b.Go();}else b.Step();}
   Console.WriteLine($"交代しながら戦闘 結果={b.phase} ターン{b.turn}");}
  var any=Party.Gear.Values.First();Console.WriteLine("例 "+any.rar+" "+any.nm+" "+Dungeon.GearStat(any));}var c0=Party.Get("eri");Console.WriteLine($"eri lv {c0.lv} skills {Party.Skills("eri").Count}");
 // カードでポン！：買う→保存→読み直し→デッキ→対戦を何回も
 {Party.Coins=100000;int buys=0,perr=0;var cnt=new System.Collections.Generic.Dictionary<string,int>();
  try{for(int i=0;i<300;i++){var r=Pon.Buy();if(r==null)throw new Exception("buy null");buys++;cnt[r.Value.card.rarity]=cnt.TryGetValue(r.Value.card.rarity,out var q)?q+1:1;}}catch(Exception e){perr++;Console.WriteLine(e);}
  int coinsAfter=Party.Coins;int total=Pon.Owned.Values.Sum();
  Pon.Deck=Pon.AutoDeck();Pon.Store();
  var f=typeof(Pon).GetField("loaded",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);Pon.Owned.Clear();Pon.Hist.Clear();Pon.Deck.Clear();f.SetValue(null,false);Pon.Load();
  int w=0,l=0,d=0;
  try{for(int i=0;i<200;i++){var g=Pon.NewGame();if(g==null)throw new Exception("game null");int guard=0;while(!g.over&&guard++<10){var s=g.me.First(x=>!x.used);Pon.Play(g,s.k);g.showing=false;}
   if(g.result=="win")w++;else if(g.result=="lose")l++;else d++;if(!g.over)throw new Exception("not over");}}catch(Exception e){perr++;Console.WriteLine(e);}
  Console.WriteLine($"ポン：購入{buys}回 コイン{coinsAfter}（期待{100000-300*buys}）所持{total}枚→読み直し{Pon.Owned.Values.Sum()}枚 履歴{Pon.Hist.Count} デッキ{string.Join(",",Pon.ValidDeck())}");
  Console.WriteLine("ポン：レア度 "+string.Join(" ",cnt.OrderBy(x=>x.Key).Select(x=>x.Key+":"+x.Value))+$"　対戦 勝{w} 負{l} 分{d}（戦績 {Pon.RecWin}/{Pon.RecLose}/{Pon.RecDraw}） err {perr}");}

 // ===== 無限の回廊・鍛冶屋 =====
 {int ierr=0,gems=0,gearAt5=0;Inf.Reset();Inf.GemHook=(n,why)=>gems+=n;int ai=Db.Areas.FindIndex(a=>J.I(a,"id")==Inf.Id);
  foreach(var id in new[]{"eri","ana","p01"}){var c=Party.Get(id);while(c.lv<500)Party.LvUp(id);}
  var lvs=new System.Collections.Generic.List<string>();
  try{for(int L=0;L<25;L++){int f0=Inf.Cur;Party.HealAll();var g=Dungeon.Enter(ai,2);if(g.diff!=0||g.n!=1)throw new Exception($"diff {g.diff} n {g.n}");
    int gc=Party.Gear.Count;bool done=false;
    for(int step=0;step<60&&!done;step++){var ds=g.Doors();var t=g.Choose(0,out var bk);
     if(bk!=null){var b=Battle.Start(ai,bk=="rand"?null:bk,1,g);for(int q=0;q<800&&(b.phase=="pick"||b.phase=="run");q++){if(b.phase=="pick"){b.AutoPick();b.Go();}else b.Step();}
      if(b.phase!="win"){Party.HealAll();continue;}
      if(bk=="boss"){if(f0%3==1)lvs.Add($"{f0}:{b.foes.Max(x=>x.lv)}");var o=g.Clear(out var un,out var fn);if(un!=null)throw new Exception("unlock "+un);done=true;}}}
    if(!done)throw new Exception("not cleared "+f0);
    if(Inf.Cur!=f0+1)throw new Exception($"cur {Inf.Cur} f0 {f0}");}
  }catch(Exception e){ierr++;Console.WriteLine(e);}
  Console.WriteLine($"回廊：いま第{Inf.Cur}層 最高{Inf.Best} ジェム{gems}（期待{120+140}） ボスLv {string.Join(" ",lvs)} 入れる層 {string.Join(",",Inf.Starts())} err {ierr}");
  // 鍛冶屋
  int ferr=0,ok=0,fail=0;Party.Coins=10000000;
  try{var tg=Dungeon.GearRoll(50,0,false,true,2);int a0=tg.atk+tg.def+tg.hp;
   while(tg.pl<Forge.Max){var m=Dungeon.GearRoll(10,0,false);var r=Forge.Enhance(tg.uid,m.uid);if(r=="ok")ok++;else if(r=="fail")fail++;else throw new Exception("null");if(Party.Gear.ContainsKey(m.uid))throw new Exception("mat left");}
   int a1=tg.atk+tg.def+tg.hp;if(Forge.Enhance(tg.uid,Dungeon.GearRoll(1,0,false).uid)!=null)throw new Exception("over max");
   var js=Save.ToJson(null);if(!js.Contains("\"pl\":10"))throw new Exception("save pl");
   foreach(var k in Party.Gear.Keys.ToList())if(Party.Gear[k].rar=="N"&&!Party.InUse(k))Party.Gear.Remove(k);
   for(int i=0;i<3;i++)Dungeon.GearRoll(20,0,false,true,0);var mx=Forge.Mix("N");if(mx==null||mx.rar!="R")throw new Exception("mix "+mx?.rar);
   Console.WriteLine($"鍛冶屋：+10まで 成功{ok} 失敗{fail} 能力合計 {a0}→{a1}（約2倍のはず） 合成N→{mx.rar} 売値{Forge.Price(tg)}");
  }catch(Exception e){ferr++;Console.WriteLine(e);}
  Console.WriteLine($"鍛冶屋 err {ferr}");}
}}
