#if SOLOSTONE_DEV_UPDATE
// The owner's developer update: `SoloStone.exe dev-update <folder>` swaps a freshly built plugin and engine into this installation through the
// normal update path (stage, staged check, journal, backups, health check, rollback). Compiled only into a build made with -p:DevUpdate=true
// (build.ps1 -DevUpdate, stage.py --dev-update). A release build has none of this, and check-payload and check-release refuse a launcher that does.
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace SoloStone
{
    public static class DevUpdateRules
    {
        public const string Command="dev-update", EngineFile="SabberStoneCore.dll", EnginePayloadPath="BepInEx/plugins/"+EngineFile;
        public static readonly string[] Files={PublicNames.PluginFile,EngineFile};
        static readonly Regex Numbered=new Regex(@"^(.+[-.])dev\.([1-9]\d{0,8})$",RegexOptions.CultureInvariant);
        internal static Options Checked(Options o) {
            if(o.DevFolder==null) throw new InvalidOperationException("Use dev-update <folder>, the folder that holds "+PublicNames.PluginFile+" and "+EngineFile+".");
            if(o.Source!=null || o.ClientPath!=null || o.App!=null || o.BackupId!=null || o.UpdatesSwitch!=null || o.Version!=null || o.ClientReference!=null || o.OutFolder!=null
                || o.WaitPid!=0 || o.HookBuild || o.DevBuild || o.NoSetup || o.AfterHelper || o.Apply || o.Remove || o.DryRun || o.DeleteSaves || o.Inno || o.Json || o.CheckOnly)
                throw new InvalidOperationException("dev-update takes a folder, and only --root, --quiet and --accept-warning.");
            o.Root=Safety.Canonical(o.Root); return o;
        }
        // Each developer build is a version of its own, newer than the installed one, so the update path, its hold and its rollback treat it like any release:
        // 1.4.0 becomes 1.4.1-dev.1, then 1.4.1-dev.2 and so on. A prerelease gets .dev.N on its end: 1.5.0-rc.1 becomes 1.5.0-rc.1.dev.1.
        // Every real release after it (1.4.1, or 1.5.0) is still newer, so the normal update path replaces a developer build.
        public static string NextVersion(string installed) {
            if(!SemVer.Valid(installed)) throw new InvalidOperationException("The installed version is unknown. "+InstallRecord.StartOver);
            string next;
            var numbered=Numbered.Match(installed);
            if(numbered.Success) next=numbered.Groups[1].Value+"dev."+(long.Parse(numbered.Groups[2].Value)+1);
            else if(installed.Contains("-")) next=installed+".dev.1";
            else { string[] parts=installed.Split('.'); next=parts[0]+"."+parts[1]+"."+(long.Parse(parts[2])+1)+"-dev.1"; }
            if(!SemVer.Valid(next) || !SemVer.Newer(next,installed)) throw new InvalidOperationException("No developer version follows "+installed+". "+InstallRecord.StartOver);
            return next;
        }
        // Exactly the two payload DLLs, as plain files. Null when the folder is right.
        public static string FolderProblem(string folder) {
            string expected=PublicNames.PluginFile+" and "+EngineFile;
            if(!Directory.Exists(folder)) return "There is no folder at "+folder+". Pass the folder that holds "+expected+". Nothing was changed.";
            Safety.NoLinks(folder);
            string[] entries=Directory.GetFileSystemEntries(folder).Select(Path.GetFileName).OrderBy(n=>n,StringComparer.OrdinalIgnoreCase).ToArray();
            bool exact=entries.Length==Files.Length && Files.All(name=>File.Exists(Path.Combine(folder,name)) && entries.Any(entry=>Safety.Same(entry,name)));
            if(!exact) return "The folder must hold exactly "+expected+", and nothing else. It holds "+(entries.Length==0?"nothing":string.Join(", ",entries))+". Nothing was changed.";
            foreach(string name in Files) {
                string file=Path.Combine(folder,name); Safety.NoLinks(file);
                var header=new byte[2];
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)) if(stream.Length<64 || stream.Read(header,0,2)!=2 || header[0]!='M' || header[1]!='Z') return name+" is not a DLL. Nothing was changed.";
            }
            return null;
        }
    }
    public sealed partial class UpdateEngine
    {
        // Runs in the app folder's launcher, under its lease, after Resume. Stages a copy of the installed app with the two DLLs and its own payload.json
        // and release.json, then hands it to Apply: the same staged check, idle checks and handoff as a downloaded release, and FinishSwap's journal,
        // backup and swap. The game copy's two DLLs, the app's payload and install.json change together; saves are only read (backup and idle check).
        public UpdateResult DevUpdate(string folder,bool acceptWarning,CancellationToken cancel=default(CancellationToken)) {
            Func<string,UpdateResult> refuse=message=>new UpdateResult { Outcome=UpdateOutcome.Refused, Message=message };
            if(string.IsNullOrWhiteSpace(folder)) return refuse("Pass the folder that holds "+PublicNames.PluginFile+" and "+DevUpdateRules.EngineFile+". Nothing was changed.");
            folder=Path.GetFullPath(folder);
            string problem=DevUpdateRules.FolderProblem(folder);
            if(problem!=null) return refuse(problem);
            if(!NoSwapInProgress) return refuse("Another update is still finishing. Start SoloStone again.");
            string idle=IdleProblem();
            if(idle!=null) return refuse(idle);
            var record=InstallRecord.Load(root);
            var info=ReleaseInfo.TryRead(App);
            if(info==null || record.Payload==null) throw new InvalidOperationException("The installed release files are incomplete. "+InstallRecord.StartOver);
            string plugin=Hashes.FileHash(Path.Combine(folder,PublicNames.PluginFile)), engine=Hashes.FileHash(Path.Combine(folder,DevUpdateRules.EngineFile));
            if(Safety.Same(plugin,record.Payload.PluginSha256) && Safety.Same(engine,record.Payload.EngineSha256)) return refuse("These two files are the ones already installed. Nothing was changed.");
            var latest=new LatestRelease { Version=DevUpdateRules.NextVersion(record.ReleaseVersion), SaveSchema=info.SaveSchema };
            Say("Preparing developer build "+latest.Version+"…");
            StageDev(folder,latest,record,info);
            return Apply(latest,acceptWarning,cancel);
        }
        // Stage's twin: the same updates\<version>\app folder and the same file checks, built from the installed app instead of a zip.
        void StageDev(string folder,LatestRelease latest,InstallRecord record,ReleaseInfo info) {
            string versionFolder=Path.Combine(Updates,latest.Version), staged=StagedApp(latest.Version), unpack=staged+".unpacking";
            if(Directory.Exists(Updates)) foreach(string other in Directory.GetDirectories(Updates)) if(!Safety.Same(other,versionFolder)) FsOps.DeleteTree(other);
            FsOps.DeleteTree(unpack); FsOps.DeleteTree(staged); Directory.CreateDirectory(unpack);
            try {
                string prefix=App+Path.DirectorySeparatorChar;
                var swapped=DevUpdateRules.Files.Select(name=>"payload/BepInEx/plugins/"+name).ToArray();
                foreach(string file in Safety.Tree(App)) {
                    string relative=file.Substring(prefix.Length).Replace(Path.DirectorySeparatorChar,'/'), name=Path.GetFileName(relative);
                    if(!relative.Contains("/") && (name.StartsWith("unins",StringComparison.OrdinalIgnoreCase) || name==".solostone-app")) continue;
                    if(swapped.Any(path=>Safety.Same(path,relative))) continue;
                    string target=Safety.Child(unpack,relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    FsOps.CopyHashed(file,target,CancellationToken.None);
                }
                var payload=Json.Read<Payload>(Path.Combine(unpack,"payload.json"));
                foreach(string name in DevUpdateRules.Files) {
                    string key="BepInEx/plugins/"+name, target=Safety.Child(Path.Combine(unpack,"payload"),key);
                    if(!payload.Files.ContainsKey(key)) throw new InvalidOperationException("The installed mod list has no "+key+". "+InstallRecord.StartOver);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    payload.Files[key]=FsOps.CopyHashed(Path.Combine(folder,name),target,CancellationToken.None);
                }
                payload.PluginSha256=payload.Files[PublicNames.PluginPayloadPath]; payload.EngineSha256=payload.Files[DevUpdateRules.EnginePayloadPath];
                Json.Save(Path.Combine(unpack,"payload.json"),payload);
                Json.Save(Path.Combine(unpack,"release.json"),new ReleaseInfo { Schema=1, Version=latest.Version, SaveSchema=info.SaveSchema, SourceRevision=info.SourceRevision });
                CheckStagedFiles(unpack,latest,record);
                Directory.Move(unpack,staged);
            } catch { FsOps.DeleteTree(unpack); throw; }
        }
    }
}
#endif
