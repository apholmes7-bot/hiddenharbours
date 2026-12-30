using System;
using System.IO;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>The person row a preset bakes with</b>, for a kit that carries person data beside its build (rig 12:
    /// <c>PERSON_FIELDS</c>, head size and stance). Person data is never a build field: the saved character
    /// stays the twenty fields, and the row rides beside the build keyed the same way.
    ///
    /// <para>The rig's own <c>BUILDS</c> hold every preset at the person defaults (<c>regular</c>, <c>plain</c>),
    /// while its committed exports and gameplay sidecars were written from the row in
    /// <see cref="CharacterRigKit.PersonRowsFile"/> (<c>builds/presets.json</c>, <c>builds.&lt;preset&gt;.person</c>).
    /// A bake that read the bare <c>BUILDS</c> would draw rig 12 at 10.3's head and stance and disagree with
    /// the kit's own sidecars, without a sound. So, like an outfit (<see cref="CharacterOutfits"/>), the row is
    /// laid into a script host's copy of <c>BUILDS</c> when the kit loads, and only into that host; the rig's
    /// bytes and its file stay as they ship.</para>
    ///
    /// <para><b>Every value is checked against the rig's own tables</b> before anything is laid on: the
    /// field must be one of <c>PERSON_FIELDS</c>, the value one of <c>PERSON_OPTIONS</c> and none of
    /// <c>RETIRED</c>, the file's revision the rig's, and every preset of the kit's preset table must have a row.
    /// The rig's <c>normBuild</c> answers an unknown value with the default, so a typo would bake a 10.3 head
    /// under rig 12's name.</para>
    /// </summary>
    public static class CharacterPersonRows
    {
        /// <summary>
        /// Lay the person row of every preset of <paramref name="kit"/>'s preset table into
        /// <paramref name="host"/>'s copy of the rig's <c>BUILDS</c>. Does nothing for a kit with no person
        /// data. Idempotent; refuses a host that already holds a different row for a preset.
        /// </summary>
        public static void Install(IRigScriptHost host, CharacterRigKit kit)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (kit == null) throw new ArgumentNullException(nameof(kit));
            if (!kit.HasPersonRows) return;

            string file = Path.Combine(kit.KitRoot, kit.PersonRowsFile);
            if (!File.Exists(file))
                throw new FileNotFoundException(
                    $"{kit} names {kit.KitFolder}/{kit.PersonRowsFile} as its person rows and it is not there.", file);

            // The file is JSON, and JSON is a JS expression: it goes in as a literal, so nothing here parses it.
            string json = File.ReadAllText(file);
            string problems = host.EvaluateString(
                $"({InstallJs})({kit.GlobalName},{json},'{kit.PresetTable}')");
            if (!string.IsNullOrEmpty(problems))
                throw new InvalidOperationException(
                    $"{kit}'s person rows ({kit.KitFolder}/{kit.PersonRowsFile}) were not laid on: {problems}");
        }

        /// <summary>
        /// The install, as one JS function of (the rig's global, the person-rows file, the name of the kit's
        /// preset table). Returns '' when every row was laid on, else every problem found, and lays nothing on
        /// unless there are none. The marker <c>__hhPerson</c> is not enumerable, so an outfit that copies its
        /// base build (<c>Object.assign</c>) takes the base's head size and stance but not the marker.
        /// </summary>
        public const string InstallJs =
            "function(G,P,tableName){" +
            "var err=[],pend=[];" +
            "if(!Array.isArray(G.PERSON_FIELDS)||!G.PERSON_OPTIONS)return 'the rig has no PERSON_FIELDS';" +
            "if(String(P.revision)!==String(G.revision))return 'the file is revision '+P.revision+', the rig '+G.revision;" +
            "var table=G[tableName];if(!Array.isArray(table))return 'the rig has no '+tableName;" +
            "var retired=G.RETIRED||{};" +
            "for(var i=0;i<table.length;i++){var k=table[i];" +
            "var e=P.builds&&P.builds[k];if(!e||!e.person){err.push(k+' has no person row');continue;}" +
            "var b=G.BUILDS[k];if(!b){err.push(k+' is not one of the rig\\'s BUILDS');continue;}" +
            "Object.keys(e.person).forEach(function(f){if(G.PERSON_FIELDS.indexOf(f)<0)err.push(k+'.'+f+' is not a person field');});" +
            "var row={};" +
            "for(var j=0;j<G.PERSON_FIELDS.length;j++){var f=G.PERSON_FIELDS[j],v=e.person[f];" +
            "if(G.pass===13&&v==null&&['footwear','eyeHeight','eyeSpacing','mouthHeight'].indexOf(f)>=0)" +
            "v=G.normBuild(k)[f];" +
            "if(v==null){err.push(k+' has no '+f);continue;}" +
            "if((retired[f]||[]).indexOf(v)>=0){err.push(k+'.'+f+' is '+v+', a retired id');continue;}" +
            "if((G.PERSON_OPTIONS[f]||[]).indexOf(v)<0){err.push(k+'.'+f+' is '+v+', which the rig does not offer');continue;}" +
            "row[f]=v;}" +
            "if(b.__hhPerson&&JSON.stringify(b.__hhPerson)!==JSON.stringify(row))err.push(k+' already holds another person row');" +
            "pend.push([k,row]);}" +
            "if(err.length)return err.join('; ');" +
            "for(var n=0;n<pend.length;n++){var key=pend[n][0],r=pend[n][1],t=G.BUILDS[key];" +
            "if(t.__hhPerson)continue;" +
            "Object.assign(t,r);" +
            "Object.defineProperty(t,'__hhPerson',{value:r,enumerable:false,configurable:true});" +
            "for(var q in r)if(t[q]!==r[q])return key+' did not take its person row (is BUILDS frozen?)';}" +
            "if(typeof G.clearCache==='function')G.clearCache();" +
            "return '';}";
    }
}
