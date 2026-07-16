using System;
using System.IO;
using System.Linq;
using BepInEx.AssemblyPublicizer;
using Mono.Cecil;

// GnollPrep -- prepares the Mac Gnomoria assemblies for Gnoll, locally on the
// user's machine (game-derived binaries are never redistributed).
//
//   GnollPrep publicize <input> <output>
//       make all members of the assembly public (BepInEx publicizer)
//
//   GnollPrep retype <assembly> [extra-search-dir ...]
//       Windows IL patch ##13 equivalent: GameEntityManager.mUpdateList
//       List<GameEntity> -> IList<GameEntity>

static int Usage()
{
    Console.Error.WriteLine("usage: GnollPrep publicize <input> <output>");
    Console.Error.WriteLine("       GnollPrep retype <assembly> [extra-search-dir ...]");
    return 1;
}

if (args.Length < 2)
    return Usage();

switch (args[0])
{
    case "publicize":
    {
        if (args.Length != 3)
            return Usage();
        AssemblyPublicizer.Publicize(args[1], args[2], new AssemblyPublicizerOptions
        {
            IncludeOriginalAttributesAttribute = false,
            Strip = false,
        });
        Console.WriteLine($"Publicized {args[1]} -> {args[2]}");
        return 0;
    }
    case "retype":
    {
        string path = args[1];
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        foreach (var dir in args.Skip(2))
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

        // reference IList`1 from the game's own corlib, not this tool's
        var ilistRef = new TypeReference(
            "System.Collections.Generic", "IList`1", module, module.TypeSystem.CoreLibrary);
        ilistRef.GenericParameters.Add(new GenericParameter("T", ilistRef));
        var ilistOfEntity = new GenericInstanceType(ilistRef);
        ilistOfEntity.GenericArguments.Add(gameEntity);

        field.FieldType = module.ImportReference(ilistOfEntity);
        asm.Write(path);
        Console.WriteLine($"Retyped mUpdateList -> IList<Game.GameEntity>: {path}");
        return 0;
    }
    default:
        return Usage();
}
