using System;
using System.IO;
using Cake.Common;
using Cake.Common.IO;
using Cake.Common.Tools.DotNet;
using Cake.Common.Tools.DotNet.Clean;
using Cake.Common.Tools.DotNet.Publish;
using Cake.Core;
using Cake.Frosting;
using Cake.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace CakeBuild;

public static class Program
{
    public static int Main(string[] args)
    {
        return new CakeHost()
            .UseContext<BuildContext>()
            .Run(args);
    }
}

public class BuildContext : FrostingContext
{
    public const string ProjectName = "ArcanumAscendant";

    public string BuildConfiguration { get; }
    public string Version { get; }
    public string Name { get; }
    public bool SkipJsonValidation { get; }
    public string ReleaseDirectory { get; }

    public BuildContext(ICakeContext context)
        : base(context)
    {
        BuildConfiguration = context.Argument(
            "configuration", "Release");

        SkipJsonValidation = context.Argument(
            "skipJsonValidation", false);

        var modInfo = context.DeserializeJsonFromFile<ModInfo>(
            $"../{ProjectName}/modinfo.json");

        ReleaseDirectory = Path.GetFullPath(
            context.Argument(
                "releaseDirectory", "../Releases"));

        Version = modInfo.Version;
        Name = modInfo.ModID;
    }
}

[TaskName("ValidateJson")]
public sealed class ValidateJsonTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        if (context.SkipJsonValidation)
        {
            return;
        }

        var jsonFiles = context.GetFiles(
            $"../{BuildContext.ProjectName}/assets/**/*.json");

        foreach (var file in jsonFiles)
        {
            try
            {
                var json = File.ReadAllText(file.FullPath);
                JToken.Parse(json);
            }
            catch (JsonException ex)
            {
                throw new Exception(
                    $"Validation failed for JSON file: " +
                    $"{file.FullPath}{Environment.NewLine}{ex.Message}",
                    ex);
            }
        }
    }
}

[TaskName("Build")]
[IsDependentOn(typeof(ValidateJsonTask))]
public sealed class BuildTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        string projectPath =
            $"../{BuildContext.ProjectName}/" +
            $"{BuildContext.ProjectName}.csproj";

        context.DotNetClean(
            projectPath,
            new DotNetCleanSettings
            {
                Configuration = context.BuildConfiguration
            });

        context.DotNetPublish(
            projectPath,
            new DotNetPublishSettings
            {
                Configuration = context.BuildConfiguration
            });
    }
}

[TaskName("Package")]
[IsDependentOn(typeof(BuildTask))]
public sealed class PackageTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        string projectName = BuildContext.ProjectName;
        string projectDirectory = $"../{projectName}";
        string releaseDirectory = context.ReleaseDirectory;

        string publishDirectory =
            $"{projectDirectory}/bin/" +
            $"{context.BuildConfiguration}/Mods/mod/publish";

        string stagingDirectory =
            $"{releaseDirectory}/{context.Name}";

        string archivePath =
            $"{releaseDirectory}/" +
            $"{context.Name}_{context.Version}.zip";

        string temporaryArchivePath = archivePath + ".tmp";

        // Explicit allowlist of published runtime files.
        string[] publishedFiles =
        {
            $"{projectName}.dll",
            $"{projectName}.deps.json",
            $"{projectName}.pdb",
            $"{projectName}.Core.dll",
            $"{projectName}.Core.pdb"
        };

        // Required repository documentation.
        string[] documentationFiles =
        {
            "LICENSE",
            "README.md",
            "CHANGELOG.md"
        };

        // Validate required inputs before changing staging files.
        foreach (string file in publishedFiles)
        {
            RequireFile(context, $"{publishDirectory}/{file}");
        }

        foreach (string file in documentationFiles)
        {
            RequireFile(context, $"../{file}");
        }

        RequireFile(context, $"{projectDirectory}/modinfo.json");

        if (!context.DirectoryExists($"{projectDirectory}/assets"))
        {
            throw new DirectoryNotFoundException(
                "Required mod assets directory was not found.");
        }

        // Preserve previously generated release archives.
        context.EnsureDirectoryExists(releaseDirectory);
        context.EnsureDirectoryExists(stagingDirectory);
        context.CleanDirectory(stagingDirectory);

        // Copy only explicitly approved published files.
        foreach (string file in publishedFiles)
        {
            context.CopyFile(
                $"{publishDirectory}/{file}",
                $"{stagingDirectory}/{file}");
        }

        // Copy license and release documentation.
        foreach (string file in documentationFiles)
        {
            context.CopyFile(
                $"../{file}",
                $"{stagingDirectory}/{file}");
        }

        // Copy mod metadata and assets.
        context.CopyFile(
            $"{projectDirectory}/modinfo.json",
            $"{stagingDirectory}/modinfo.json");

        context.CopyDirectory(
            $"{projectDirectory}/assets",
            $"{stagingDirectory}/assets");

        // Include the mod icon when available.
        if (context.FileExists($"{projectDirectory}/modicon.png"))
        {
            context.CopyFile(
                $"{projectDirectory}/modicon.png",
                $"{stagingDirectory}/modicon.png");
        }

        // Build a temporary archive before replacing an existing
        // archive of the same version.
        if (File.Exists(temporaryArchivePath))
        {
            File.Delete(temporaryArchivePath);
        }

        try
        {
            context.Zip(stagingDirectory, temporaryArchivePath);

            File.Move(
                temporaryArchivePath,
                archivePath,
                overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryArchivePath))
            {
                File.Delete(temporaryArchivePath);
            }
        }

        Console.WriteLine();
        Console.WriteLine("Release package created successfully:");
        Console.WriteLine(Path.GetFullPath(archivePath));
    }

    private static void RequireFile(
        BuildContext context,
        string path)
    {
        if (!context.FileExists(path))
        {
            throw new FileNotFoundException(
                $"Required packaging file was not found: {path}",
                path);
        }
    }
}

[TaskName("Default")]
[IsDependentOn(typeof(PackageTask))]
public class DefaultTask : FrostingTask
{
}