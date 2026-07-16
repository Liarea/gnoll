using System;
using System.IO;
using System.Linq;
using Mono.Cecil;

// Mac equivalent of Gnoll's Windows IL patch ##13:
// retype Game.GameEntityManager.mUpdateList from List<GameEntity> to
// IList<GameEntity> so FasterEntityProcessing can swap in its own
// IList implementation at runtime. The game methods that use List-specific
// IL on this field are Harmony-replaced by the mod itself (see
// mac/overrides/FasterEntityProcessing/ModMain.cs).

if (args.Length < 1)
{
    Console.Error.WriteLine("usage: GnollRetype <path-to-Gnomoria.exe> [extra-search-dir ...]");
    return 1;
}

string path = args[0];
var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
foreach (var dir in args.Skip(1))
    resolver.AddSearchDirectory(dir);

using var asm = AssemblyDefinition.ReadAssembly(path,
    new ReaderParameters { AssemblyResolver = resolver, InMemory = true });
var module = asm.MainModule;

var gem = module.GetType("Game.GameEntityManager")
    ?? throw new Exception("Game.GameEntityManager not found");
var field = gem.Fields.FirstOrDefault(f => f.Name == "mUpdateList")
    ?? throw new Exception("mUpdateList field not found");

if (field.FieldType.FullName.StartsWith("System.Collections.Generic.IList"))
{
    Console.WriteLine("mUpdateList is already IList<GameEntity>; nothing to do");
    return 0;
}

var gameEntity = module.GetType("Game.GameEntity")
    ?? throw new Exception("Game.GameEntity not found");

// Build IList`1 reference against the game's own corlib (mscorlib 4.0),
// not this tool's runtime corlib.
var ilistRef = new TypeReference(
    "System.Collections.Generic", "IList`1", module, module.TypeSystem.CoreLibrary);
ilistRef.GenericParameters.Add(new GenericParameter("T", ilistRef));
var ilistOfEntity = new GenericInstanceType(ilistRef);
ilistOfEntity.GenericArguments.Add(gameEntity);

Console.WriteLine($"Retyping {field.FullName}");
field.FieldType = module.ImportReference(ilistOfEntity);

asm.Write(path);
Console.WriteLine($"Written: {path} (mUpdateList -> IList<Game.GameEntity>)");
return 0;
