using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SoloStone;

static partial class Program
{
    // The owner's developer update (DevUpdate.cs, -p:DevUpdate=true only). This test build defines its symbol, so the engine half runs here;
    // the release half is the source and binary checks at the end.
    static string DevFolder(Fixture f,string name,string plugin,string engine) {
        string folder=Path.Combine(f.Base,name); Directory.CreateDirectory(folder);
        if(plugin!=null) File.WriteAllText(Path.Combine(folder,"SoloStone.Plugin.dll"),"MZ"+plugin.PadRight(80,'.'));
        if(engine!=null) File.WriteAllText(Path.Combine(folder,"SabberStoneCore.dll"),"MZ"+engine.PadRight(80,'.'));
        return folder;
    }
    // What RunGame and the plugin check before a launch: the copy, the recorded payload, and the shipped payload.json, all against the game copy.
    static void LaunchChecksPass(Fixture f,string folder,string point) {
        var record=InstallRecord.Load(f.Root);
        record.Payload.Verify(record.Client);
        Json.Read<Payload>(Path.Combine(f.App,"payload.json")).Verify(record.Client);
        string plugin=Hashes.FileHash(Path.Combine(folder,"SoloStone.Plugin.dll")), engine=Hashes.FileHash(Path.Combine(folder,"SabberStoneCore.dll"));
        Check(record.Payload.PluginSha256==plugin && record.Payload.EngineSha256==engine && record.Payload.Files[PublicNames.PluginPayloadPath]==plugin,"the record pins the new plugin and engine, "+point);
        Check(Hashes.FileHash(Path.Combine(f.Client,"BepInEx","plugins","SoloStone.Plugin.dll"))==plugin && Hashes.FileHash(Path.Combine(f.Client,"BepInEx","plugins","SabberStoneCore.dll"))==engine,"the game copy runs the new files, "+point);
        Check(ReleaseInfo.TryRead(f.App).Version==record.ReleaseVersion,"release.json names the developer version, "+point);
    }
    static UpdateResult Dev(Fixture f,string folder,UpdateEngine engine=null) {
        f.Host.HelperResult=null;
        var result=(engine??f.Engine()).DevUpdate(folder,false);
        return f.Host.HelperResult??result;
    }
    static void DevUpdateTests(string temp) {
        // Version naming.
        foreach(var (from,to) in new[]{("1.0.0","1.0.1-dev.1"),("1.0.1-dev.1","1.0.1-dev.2"),("1.0.1-dev.9","1.0.1-dev.10"),("2.0.0-rc.1","2.0.0-rc.1.dev.1"),("2.0.0-rc.1.dev.4","2.0.0-rc.1.dev.5"),("0.1.0-prototype","0.1.0-prototype.dev.1")})
            Check(DevUpdateRules.NextVersion(from)==to && SemVer.Newer(to,from),"developer version after "+from+" is "+to);
        Check(SemVer.Newer("1.0.1","1.0.1-dev.7") && SemVer.Newer("2.0.0","2.0.0-rc.1.dev.1"),"the next real release replaces a developer build");
        Refuses(()=>DevUpdateRules.NextVersion("not a version"),"an unknown installed version");
        // Command line: a folder, and only --root, --quiet and --accept-warning beside it.
        string root=Path.Combine(temp,"dev-opts");
        var parsed=Options.Parse(new[]{"dev-update",Path.Combine(temp,"dlls"),"--root",root,"--accept-warning"});
        Check(parsed.Command=="dev-update" && parsed.DevFolder==Path.Combine(temp,"dlls") && parsed.AcceptWarning,"dev-update <folder> parses");
        Refuses(()=>Options.Parse(new[]{"dev-update","--root",root}),"dev-update without a folder");
        Refuses(()=>Options.Parse(new[]{"dev-update",Path.Combine(temp,"dlls"),"--source",temp,"--root",root}),"dev-update with another command's option");
        Refuses(()=>Options.Parse(new[]{"check-client","--dev-build","--root",root}),"--dev-build belongs to check-payload");

        // A wrong file set, or a busy machine: refused with a sentence, nothing changed, nothing staged.
        var f=NewFixture(temp); string original=f.Code, saves=TreeHash(f.Saves);
        string good=DevFolder(f,"dlls","dev plugin 1","dev engine 1");
        Func<string,string> refusal=folder=>{ var r=f.Engine().DevUpdate(folder,false); Check(r.Outcome==UpdateOutcome.Refused && f.Code==original && !Directory.Exists(Path.Combine(f.Root,"updates")) && f.Host.HandOffs==0,"refused and untouched: "+r.Message); return r.Message; };
        Check(refusal(DevFolder(f,"empty",null,null)).Contains("exactly SoloStone.Plugin.dll and SabberStoneCore.dll"),"an empty folder is refused");
        Check(refusal(DevFolder(f,"one",null,"engine")).Contains("It holds SabberStoneCore.dll."),"a missing plugin is refused");
        Check(refusal(DevFolder(f,"no-engine","plugin",null)).Contains("exactly"),"a missing engine is refused");
        string extra=DevFolder(f,"extra","plugin","engine"); File.WriteAllText(Path.Combine(extra,"SoloStone.Plugin.pdb"),"symbols");
        Check(refusal(extra).Contains("SoloStone.Plugin.pdb"),"an extra file is refused and named");
        string sub=DevFolder(f,"sub","plugin","engine"); Directory.CreateDirectory(Path.Combine(sub,"BepInEx"));
        Check(refusal(sub).Contains("BepInEx"),"a subfolder is refused");
        string renamed=DevFolder(f,"renamed",null,"engine"); File.WriteAllText(Path.Combine(renamed,"HSNativeUIProbe.dll"),"MZ".PadRight(80,'.'));
        Check(refusal(renamed).Contains("exactly"),"another plugin name is refused");
        string text=DevFolder(f,"text","plugin","engine"); File.WriteAllText(Path.Combine(text,"SabberStoneCore.dll"),"not a library at all, just text".PadRight(80,'.'));
        Check(refusal(text).Contains("is not a DLL"),"a file that is not a DLL is refused");
        Check(refusal(Path.Combine(f.Base,"absent")).Contains("no folder"),"a missing folder is refused");
        f.Host.Busy="Hearthstone is running. Quit it first.";
        Check(refusal(good)=="Hearthstone is running. Quit it first.","refused while the game or Battle.net runs");
        f.Host.Busy=null;
        // Upstream #149 (merged from 0.7.0): a stored pending match no longer blocks (the game settles it on start); waiting rewards do.
        File.WriteAllText(Path.Combine(f.Saves,"profile.xml"),ProfileXml(15,reward:"r1")); original=f.Code; saves=TreeHash(f.Saves);
        Check(refusal(good).Contains("rewards"),"refused with match rewards waiting");
        File.WriteAllText(Path.Combine(f.Saves,"profile.xml"),ProfileXml(15)); original=f.Code; saves=TreeHash(f.Saves);
        string program=Source("Program.cs"), branch=Body(program,"if(o.Command==DevUpdateRules.Command) {","#endif");
        Check(program.IndexOf("using(var lease=OpenLease(o.Root))",StringComparison.Ordinal)<program.IndexOf(branch,StringComparison.Ordinal) && program.IndexOf("engine.Resume()",StringComparison.Ordinal)<program.IndexOf(branch,StringComparison.Ordinal)
            && branch.IndexOf("WindowsHost.RequireIdle(o.Root)",StringComparison.Ordinal)<branch.IndexOf("engine.DevUpdate(",StringComparison.Ordinal),"the command runs under the lease, after Resume, and only while idle");

        // The swap: the game copy, the app's payload and install.json together; the launcher and the saves stay.
        string exe=Hashes.FileHash(Path.Combine(f.App,"SoloStone.exe")), config=TreeHash(Path.Combine(f.Client,"BepInEx","config"));
        var swapped=Dev(f,good);
        Check(swapped.Outcome==UpdateOutcome.Swapped && f.Host.HandOffs==1 && f.Host.LastHelper==Path.Combine(f.Root,"updates","1.0.1-dev.1","app"),"a developer update hands the swap to the staged launcher: "+swapped.Message);
        Check(InstallRecord.Load(f.Root).ReleaseVersion=="1.0.1-dev.1" && f.Engine().Journal.Phase==SwapJournal.Swapped && f.Engine().Journal.Health=="pending","the install is the developer version, waiting for its first start");
        LaunchChecksPass(f,good,"first developer update");
        Check(Hashes.FileHash(Path.Combine(f.App,"SoloStone.exe"))==exe,"the launcher itself is not replaced");
        Check(TreeHash(f.Saves)==saves && TreeHash(Path.Combine(f.Client,"BepInEx","config"))==config,"saves and settings untouched");
        Check(File.Exists(Path.Combine(f.Root,"releases","1.0.0","client","BepInEx","plugins","SoloStone.Plugin.dll")),"the previous files are kept for the rollback");
        string installed=f.Code; var again=f.Engine().DevUpdate(good,false);
        Check(again.Outcome==UpdateOutcome.Refused && again.Message.Contains("already installed") && f.Code==installed,"the same two files again are refused");
        f.Engine().ReportHealth(HealthOutcome.Confirmed,null);
        Check(f.Engine().PreviousVersion()=="1.0.0","after its first start the rollback target is the version before it");
        string dev1=f.Code;
        // A second build, then Roll back: exactly the first build's files again.
        string second=DevFolder(f,"dlls2","dev plugin 2","dev engine 1");
        Check(Dev(f,second).Outcome==UpdateOutcome.Swapped && InstallRecord.Load(f.Root).ReleaseVersion=="1.0.1-dev.2","the next build is the next developer version");
        LaunchChecksPass(f,second,"second developer update");
        f.Engine().ReportHealth(HealthOutcome.Confirmed,null);
        var back=f.Engine().Rollback();
        Check(back.Outcome==RollbackOutcome.Done && back.Version=="1.0.1-dev.1" && f.Code==dev1 && TreeHash(f.Saves)==saves,"Roll back restores the files from before the developer update: "+back.Message);
        LaunchChecksPass(f,good,"after the rollback");
        // An update applied twice without a start in between: the pending one is undone first, so the rollback target stays the confirmed version.
        var g=NewFixture(temp); string gOriginal=g.Code;
        Check(Dev(g,DevFolder(g,"a","a","a")).Outcome==UpdateOutcome.Swapped && Dev(g,DevFolder(g,"b","b","b")).Outcome==UpdateOutcome.Swapped,"two developer updates in a row");
        Check(InstallRecord.Load(g.Root).ReleaseVersion=="1.0.1-dev.2" && g.Engine().Journal.From=="1.0.0","the second replaces the unconfirmed first");
        Check(g.Engine().Rollback().Outcome==RollbackOutcome.Done && g.Code==gOriginal,"and Roll back returns to the release");
        FsOps.DeleteTree(f.Base); FsOps.DeleteTree(g.Base);

        // Killed at every step: the next start (Resume) leaves one whole version, the developer build or the one before, and the saves as they were.
        int crashes=0;
        for(int point=0;;point++) {
            var h=NewFixture(temp); string before=h.Code, savesBefore=TreeHash(h.Saves), folder=DevFolder(h,"dlls","crash plugin","crash engine");
            int seen=0; bool crashed=false;
            var engine=h.Engine(label=>{ ExeInPlace(h); if(seen++==point) { crashed=true; throw new SimulatedCrash(); } });
            try { Dev(h,folder,engine); } catch(SimulatedCrash) { }
            if(!crashed) { FsOps.DeleteTree(h.Base); break; }
            crashes++;
            h.Engine().Resume();
            ExeInPlace(h);
            if(InstallRecord.Load(h.Root).ReleaseVersion=="1.0.1-dev.1") {
                Check(h.Engine().Journal?.Phase==SwapJournal.Swapped,"a finished developer swap waits for its health check, point "+point);
                LaunchChecksPass(h,folder,"point "+point);
            } else Check(h.Code==before && !h.Engine().JournalActive,"the previous version exactly, point "+point);
            Check(TreeHash(h.Saves)==savesBefore,"saves untouched by a kill at point "+point);
            Check(Dev(h,DevFolder(h,"again","again plugin","again engine")).Outcome==UpdateOutcome.Swapped,"the next developer update works after the kill, point "+point);
            FsOps.DeleteTree(h.Base);
        }
        Check(crashes>20,"the developer swap was killed at every step: "+crashes);

        // A release launcher has none of it: the command, its options and its file are compiled only with -p:DevUpdate=true.
        string project=Source("SoloStone.Launcher.csproj");
        Check(Regex.IsMatch(project,@"<PropertyGroup Condition=""'\$\(DevUpdate\)' == 'true'""><DefineConstants>\$\(DefineConstants\);SOLOSTONE_DEV_UPDATE</DefineConstants></PropertyGroup>") && Regex.Matches(project,"SOLOSTONE_DEV_UPDATE").Count==1,"the symbol only with an explicit DevUpdate build");
        Check(Source("DevUpdate.cs").StartsWith("#if SOLOSTONE_DEV_UPDATE\n",StringComparison.Ordinal) && Source("DevUpdate.cs").TrimEnd().EndsWith("#endif",StringComparison.Ordinal) && Regex.Matches(Source("DevUpdate.cs"),@"^\s*#(if|endif)\b",RegexOptions.Multiline).Count==2,"DevUpdate.cs is one region, empty in a release");
        string dash=string.Concat("dev","-update");
        foreach(string file in LauncherSources()) {
            string release=Regex.Replace(Source(file),@"#if SOLOSTONE_DEV_UPDATE\n.*?#endif\n","",RegexOptions.Singleline);
            Check(!release.Contains(dash) && !release.Contains("DevUpdateRules") && !release.Contains("DevFolder") && !release.Contains("engine.DevUpdate("),"a release build of "+file+" has no developer update");
            Check(!Regex.IsMatch(Source(file),@"^\s*#if\s+(!|.*[&|]).*SOLOSTONE_DEV_UPDATE",RegexOptions.Multiline),file+" uses only the plain developer switch");
        }
        string built=FindOut("out","app","SoloStone.exe");
        if(built==null) Skip("release launcher scan for the developer update: installer/out/app is not built");
        // build.ps1 -DevUpdate runs these tests on its own in-tree developer launcher and says so; check-release still refuses that launcher.
        else if(Environment.GetEnvironmentVariable("SOLOSTONE_DEV_BUILD")=="1") Check(ReleaseScan.Found(File.ReadAllBytes(built),ReleaseScan.DevUpdateTokens()).Length==1,"the built developer launcher has the developer update command");
        else Check(ReleaseScan.Found(File.ReadAllBytes(built),ReleaseScan.DevUpdateTokens()).Length==0,"the built release launcher has no developer update command");
        Check(ReleaseScan.LauncherTokens().Contains(dash) && ReleaseScan.DevUpdateTokens().SequenceEqual(new[]{dash}),"the release scan looks for the command name");
        // build.ps1 and stage.py pass the flag, name the output, and never run the release check on such a build.
        string script=Source("build.ps1");
        Check(script.Contains("[switch]$DevUpdate") && script.Contains("'-p:DevUpdate=true'") && script.Contains("'--dev-build'") && script.Contains("-DEV-UPDATE") && script.Contains("devUpdate=[bool]$DevUpdate"),"build.ps1 -DevUpdate builds, checks and names a developer build");
        Check(script.IndexOf("if (-not $HookBuild -and -not $DevUpdate) {",StringComparison.Ordinal)>0 && script.IndexOf("if (-not $HookBuild -and -not $DevUpdate) {",StringComparison.Ordinal)<script.IndexOf("'check-release'",StringComparison.Ordinal),"build.ps1 skips the release check for a developer build, which would refuse it");
    }
}
