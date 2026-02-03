using System.CommandLine;
using System.CommandLine.Parsing;
using System.Runtime.InteropServices;

using SAPTeam.Kryptor.Helpers;

using Spectre.Console;

namespace SAPTeam.Kryptor.Cli
{
    public class Program
    {
        public static CliContext Context { get; } = CommonTK.Context.Register<CliContext>();

        public static int Main(string[] args)
        {
            RootCommand root = GetRootCommand();
            return root.Parse(args).Invoke();
        }

        static GridColumn GetNiceColumn()
        {
            return new GridColumn().NoWrap().PadRight(4);
        }

        public static RootCommand GetRootCommand()
        {
            // Global options
            var verbose = new Option<bool>("--verbose", "-v") { Description = "Shows more detailed informations in console output" };
            var quiet = new Option<bool>("--quiet", "-q") { Description = "Prevents showing output in console. Only errors and crashes will be shown." };
            var noColor = new Option<bool>("--no-color") { Description = "Disables showing messages with colors" };

            var debugInfo = new Option<bool>("--debug-info", "-V") { Description = "Show build information" };

            var root = new RootCommand("Kryptor Command-Line Interface");
            root.Options.Add(verbose);
            root.Options.Add(quiet);
            root.Options.Add(noColor);
            root.Options.Add(debugInfo);

            root.SetAction(parseResult =>
            {
                if (parseResult.GetValue(debugInfo))
                {
                    DebugInfo();
                }
                else
                {
                    Console.Error.WriteLine("To view help message, run kryptor --help");
                }
            });

            // Common Data Processing Options
            var blockSize = new Option<int>("--block-size", "-b") { Description = "Determines the block size for data processing", DefaultValueFactory = _ => Kes.DefaultBlockSize };
            
            var provider = new Option<string>("--provider", "-p") { Description = "Determines the crypto provider to process data", DefaultValueFactory = _ => CryptoProviderFactory.GetDefaultProvider() };
            provider.Validators.Add(result =>
            {
                try
                {
                    string id = result.GetValueOrDefault<string>() ?? CryptoProviderFactory.GetDefaultProvider();
                    CryptoProviderFactory.ResolveId(id);
                }
                catch (Exception ex)
                {
                    result.AddError(ex.Message);
                }
            });

            var parameters = new Option<string[]>("--extra-parameters", "-X") { Description = "Extra parameters to pass to the crypto provider, comma delimited", AllowMultipleArgumentsPerToken = true };
            parameters.Validators.Add(result =>
            {
                var values = result.GetValueOrDefault<string[]>();
                if (values == null || values.Length == 0)
                {
                    result.AddError("You must specify at least one parameter");
                }
            });

            var continuous = new Option<bool>("--continuous", "-c") { Description = "Enables using the Continuous method" };
            var removeHash = new Option<bool>("--remove-hash", "-r") { Description = "Removes the block hash to increase the security" };
            var dbp = new Option<bool>("--dbp", "-d") { Description = "Enables the Dynamic Block Processing" };
            var outputPath = new Option<string>("--output", "-o") { Description = "The output directory. by default it points to the current directory.", DefaultValueFactory = _ => Path.GetFullPath(".") };
            
            var keystore = new Option<string>("--keystore", "-k") { Description = "Keystore file path or transformer token", Required = true };
            keystore.Validators.Add(result =>
            {
                string value = result.GetValueOrDefault<string>();
                if (value != null && !File.Exists(value) && !TransformerToken.IsValid(value))
                {
                    result.AddError("Invalid token or keystore file not found");
                }
            });

            var files = new Argument<string[]>("files") { Description = "Files or folders to be processed" };

            // Encryption Command
            var hVerbose = new Option<int>("--header", "-H") { Description = "Determines the amount of data stored in the header. 0 means no data and 3 means all data needed to decrypt the file (except the keystore)", DefaultValueFactory = _ => 2 };
            var keyChain = new Option<string>("--keychain", "-K") { Description = "Determines the key chain json file to store files unique identifiers and keystore information to it" };
            var obfuscate = new Option<bool>("--obfuscate", "-O") { Description = "Obfuscates encrypted file name by renaming it to a random file name" };

            var encCmd = new Command("encrypt", "Encrypts files with keystore");
            encCmd.Aliases.Add("e");
            encCmd.Options.Add(blockSize);
            encCmd.Options.Add(provider);
            encCmd.Options.Add(parameters);
            encCmd.Options.Add(continuous);
            encCmd.Options.Add(removeHash);
            encCmd.Options.Add(dbp);
            encCmd.Options.Add(hVerbose);
            encCmd.Options.Add(keyChain);
            encCmd.Options.Add(obfuscate);
            encCmd.Options.Add(outputPath);
            encCmd.Options.Add(keystore);
            encCmd.Arguments.Add(files);

            encCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                var dpo = new DataProcessingOptions
                {
                    BlockSize = parseResult.GetValue(blockSize),
                    Provider = parseResult.GetValue(provider),
                    Parameters = parseResult.GetValue(parameters)?.SelectMany(p => p.Split(',')).ToArray() ?? Array.Empty<string>(),
                    Continuous = parseResult.GetValue(continuous),
                    RemoveHash = parseResult.GetValue(removeHash),
                    DynamicBlockProcessing = parseResult.GetValue(dbp),
                    OutputPath = parseResult.GetValue(outputPath),
                    KeyStore = parseResult.GetValue(keystore),
                    Files = parseResult.GetValue(files) ?? Array.Empty<string>()
                };

                EncryptionSessionHost sessionHost = new EncryptionSessionHost(globalOptions, dpo, parseResult.GetValue(hVerbose), parseResult.GetValue(keyChain), parseResult.GetValue(obfuscate));
                Context.NewSessionHost(sessionHost);
            });

            // Decryption Command
            var decCmd = new Command("decrypt", "Decrypts files with keystore");
            decCmd.Aliases.Add("d");
            decCmd.Options.Add(blockSize);
            decCmd.Options.Add(provider);
            decCmd.Options.Add(parameters);
            decCmd.Options.Add(continuous);
            decCmd.Options.Add(removeHash);
            decCmd.Options.Add(dbp);
            decCmd.Options.Add(outputPath);
            decCmd.Options.Add(keystore);
            decCmd.Arguments.Add(files);

            decCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                var dpo = new DataProcessingOptions
                {
                    BlockSize = parseResult.GetValue(blockSize),
                    Provider = parseResult.GetValue(provider),
                    Parameters = parseResult.GetValue(parameters)?.SelectMany(p => p.Split(',')).ToArray() ?? Array.Empty<string>(),
                    Continuous = parseResult.GetValue(continuous),
                    RemoveHash = parseResult.GetValue(removeHash),
                    DynamicBlockProcessing = parseResult.GetValue(dbp),
                    OutputPath = parseResult.GetValue(outputPath),
                    KeyStore = parseResult.GetValue(keystore),
                    Files = parseResult.GetValue(files) ?? Array.Empty<string>()
                };

                DecryptionSessionHost sessionHost = new DecryptionSessionHost(globalOptions, dpo);
                Context.NewSessionHost(sessionHost);
            });

            // Add commands
            root.Subcommands.Add(GetGenerateCommand(verbose, quiet, noColor));
            root.Subcommands.Add(GetAnalyzeCommand(verbose, quiet, noColor, keystore));
            root.Subcommands.Add(GetWordlistCommand(verbose, quiet, noColor));
            root.Subcommands.Add(GetKeyChainCommand(verbose, quiet, noColor));
            root.Subcommands.Add(GetHeaderCommand(verbose, quiet, noColor));
            root.Subcommands.Add(encCmd);
            root.Subcommands.Add(decCmd);

            return root;
        }

        private static void DebugInfo()
        {
            var mainGrid = new Grid()
                                    .AddColumn(GetNiceColumn())
                                    .AddColumn()
                                    .AddRow("Build Time", BuildInformation.BuildTime.ToLocalTime().ToString("MMM dd, yyyy HH:mm:ss"))
                                    .AddRow("Build Configuration", BuildInformation.Branch.ToString())
                                    .AddRow("Target Framework", BuildInformation.TargetFramework)
                                    .AddRow("Target Platform", BuildInformation.TargetPlatform)
                                    .AddRow("AOT Compiled", $"[{ColorizeBool(BuildInformation.IsAot)}]{BuildInformation.IsAot}[/]")
                                    .AddRow("Application Version", BuildInformation.ApplicationVersion.ToString())
                                    .AddRow("Application Informational Version", BuildInformation.ApplicationInformationalVersion.ToString())
                                    .AddRow("Kryptor Client Utility Version", BuildInformation.ClientVersion.ToString(3))
                                    .AddRow("Kryptor Engine Version", BuildInformation.EngineVersion.ToString(3))
                                    .AddRow("KES API Version", Kes.Version.ToString(2))
                                    .AddRow("KES API Minimum Supported Version", Kes.MinimumSupportedVersion.ToString(2));

            var envGrid = new Grid()
                .AddColumn(GetNiceColumn())
                .AddColumn()
                .AddRow("Async Compatible", $"{AsyncCompat.IsAsyncCompatible}")
                .AddRow("Application data directory", $"{Context.ApplicationDataDirectory}")
                .AddRow("Data directory is writable", $"{Context.ApplicationDataDirectoryIsWritable}");

            var mainPanel = new Panel(mainGrid)
                .Header("Build Info");

            var envPanel = new Panel(envGrid)
                .Header("Environment Info");

            AnsiConsole.Write(new Columns(mainPanel, envPanel));

            Dictionary<string, CryptoProvider> cryptoProviders = CryptoProviderFactory.GetProviders();
            if (cryptoProviders.Count == 0) return;

            AnsiConsole.WriteLine();
            AnsiConsole.Write(new Rule("Registered Crypto Providers").LeftJustified());
            AnsiConsole.WriteLine();

            var providerCards = new List<Panel>();

            foreach (KeyValuePair<string, CryptoProvider> provider in cryptoProviders)
            {
                var g = new Grid()
                    .AddColumn(GetNiceColumn())
                    .AddColumn()
                    .AddRow("Aliases", provider.Key.Replace("kryptor:", $"[{Color.DarkCyan}]kryptor:[/]"));

                foreach (var alias in CryptoProviderFactory.GetAliases(provider.Key))
                {
                    g.AddRow("", alias.Replace("kryptor:", $"[{Color.DarkCyan}]kryptor:[/]"));
                }

                g.AddRow("Is Secure", $"[{ColorizeBool(provider.Value.IsSecure)}]{provider.Value.IsSecure}[/]");

                g.AddRow("E&D Chunk Size", $"{provider.Value.EncryptionChunkSize}/{provider.Value.DecryptionChunkSize}");

                providerCards.Add(new Panel(g)
                    .Header(provider.Value.Name));
            }

            AnsiConsole.Write(new Columns(providerCards));
        }

        private static Color ColorizeBool(bool value) => value ? Color.LightGreen : Color.Red;

        private static Command GetHeaderCommand(Option<bool> verbose, Option<bool> quiet, Option<bool> noColor)
        {
            var filePath = new Argument<string>("file") { Description = "Path of an encrypted file" };

            var headCmd = new Command("header", "Gets informations about an encrypted file");
            headCmd.Aliases.Add("h");
            headCmd.Arguments.Add(filePath);

            headCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                HeaderReaderSessionHost sessionHost = new HeaderReaderSessionHost(globalOptions, parseResult.GetValue(filePath));
                Context.NewSessionHost(sessionHost);
            });

            return headCmd;
        }

        private static Command GetKeyChainCommand(Option<bool> verbose, Option<bool> quiet, Option<bool> noColor)
        {
            var keyChainPath = new Argument<string>("keychain") { Description = "Path of an existing keychain file or folder" };
            var filePath = new Argument<string>("file") { Description = "Path of an encrypted file" };

            var kcCmd = new Command("keychain", "Gets informations about an encrypted file in a keychain file");
            kcCmd.Aliases.Add("k");
            kcCmd.Arguments.Add(keyChainPath);
            kcCmd.Arguments.Add(filePath);

            kcCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                KeyChainReaderSessionHost sessionHost = new KeyChainReaderSessionHost(globalOptions, parseResult.GetValue(keyChainPath), parseResult.GetValue(filePath));
                Context.NewSessionHost(sessionHost);
            });

            return kcCmd;
        }

        private static Command GetGenerateCommand(Option<bool> verbose, Option<bool> quiet, Option<bool> noColor)
        {
            var generateGenerator = new Option<KeyStoreGenerator>("--random", "-r")
            {
                Description = "Determines a random key generator to generate keystore in a non-deterministic method.",
                DefaultValueFactory = _ => !RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && File.Exists("/dev/random") ? KeyStoreGenerator.Unix : KeyStoreGenerator.CryptoRng
            };

            var generateToken = new Option<TransformerToken>("--token", "-t") { Description = "Determines the transformer token to generate keystore with a deterministic method" };
            generateToken.Validators.Add(result =>
            {
                var value = result.GetValueOrDefault<TransformerToken>();
                // Validation is handled by the parser
            });

            var generateSize = new Option<int>("--size", "-s") { Description = "Determines the keystore size. it's recommended to choose sizes larger than 256. This argument is not respected in transformer token generation because the token itself has a size argument." };
            var generateMargin = new Option<int>("--margin", "-m") { Description = "Adds an extra small size to the generated keystore size. it could increase the security of the keystore. this option works in both random and token based generation." };
            var generateOutput = new Option<string>("--output", "-o") { Description = "Determines the file name of the generated keystore. if no name is specified, the keystore's fingerprint will be used as file name." };

            var genCmd = new Command("generate", "Generates a new keystore");
            genCmd.Aliases.Add("g");
            genCmd.Options.Add(generateGenerator);
            genCmd.Options.Add(generateToken);
            genCmd.Options.Add(generateSize);
            genCmd.Options.Add(generateMargin);
            genCmd.Options.Add(generateOutput);

            genCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                KeyStoreGenerateSessionHost sessionHost = new KeyStoreGenerateSessionHost(
                    globalOptions,
                    parseResult.GetValue(generateGenerator),
                    parseResult.GetValue(generateSize),
                    parseResult.GetValue(generateToken),
                    parseResult.GetValue(generateMargin),
                    parseResult.GetValue(generateOutput));
                Context.NewSessionHost(sessionHost);
            });

            return genCmd;
        }

        private static Command GetAnalyzeCommand(Option<bool> verbose, Option<bool> quiet, Option<bool> noColor, Option<string> keystore)
        {
            var analyzeJobs = new Option<int>("--jobs", "-j") { Description = "Determines the number of concurrent jobs" };

            var anCmd = new Command("analyze", "Analyzes the keystore security");
            anCmd.Aliases.Add("a");
            anCmd.Options.Add(analyzeJobs);
            anCmd.Options.Add(keystore);

            anCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                KeyStoreAnalyze.SessionHost sessionHost = new KeyStoreAnalyze.SessionHost(globalOptions, parseResult.GetValue(analyzeJobs), parseResult.GetValue(keystore));
                Context.NewSessionHost(sessionHost);
            });

            return anCmd;
        }

        private static Command GetWordlistCommand(Option<bool> verbose, Option<bool> quiet, Option<bool> noColor)
        {
            var wlCmd = new Command("wordlist", "Queries the given word in installed wordlists");
            wlCmd.Aliases.Add("w");

            var queryWord = new Argument<string>("word") { Description = "The word to query in wordlists" };
            var queryWordlist = new Option<string>("--wordlist", "-w") { Description = "The wordlist to do query. if not specified, all installed wordlists will be queried." };

            var wlQuryCmd = new Command("query", "searches for the given word in the wordlists");
            wlQuryCmd.Aliases.Add("q");
            wlQuryCmd.Arguments.Add(queryWord);
            wlQuryCmd.Options.Add(queryWordlist);

            wlQuryCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                Wordlist.QuerySessionHost sessionHost = new Wordlist.QuerySessionHost(globalOptions, parseResult.GetValue(queryWord), parseResult.GetValue(queryWordlist));
                Context.NewSessionHost(sessionHost);
            });

            wlCmd.Subcommands.Add(wlQuryCmd);

            var doOptimize = new Option<bool>("--optimize") { Description = "Removes all duplicated entries from wordlists. Note: this process requires high amount of ram. if you recieve memory related exceptions, you must disable this option." };

#if !LIGHT
            var indexSource = new Argument<string>("source") { Description = "The source index v1 file" };

            var wlIndexCmd = new Command("index", "Generates index files (Internal use)");
            wlIndexCmd.Options.Add(doOptimize);
            wlIndexCmd.Arguments.Add(indexSource);

            wlIndexCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                Wordlist.IndexSessionHost sessionHost = new Wordlist.IndexSessionHost(globalOptions, parseResult.GetValue(doOptimize), parseResult.GetValue(indexSource));
                Context.NewSessionHost(sessionHost);
            });

            wlCmd.Subcommands.Add(wlIndexCmd);

            var installList = new Option<bool>("--list", "-l") { Description = "Lists all available wordlists" };
            var installAll = new Option<bool>("--all", "-a") { Description = "Installs all available wordlists" };
            var installRecommended = new Option<bool>("--recommended", "-r") { Description = "Installs all small-sized wordlists" };
            var installIds = new Argument<string[]>("wordlist") { Description = "Id of wordlists to install, list of available wordlists could be found by --list option" };

            var wlInsCmd = new Command("install", "Installs new wordlists");
            wlInsCmd.Aliases.Add("i");
            wlInsCmd.Options.Add(installList);
            wlInsCmd.Options.Add(installAll);
            wlInsCmd.Options.Add(installRecommended);
            wlInsCmd.Options.Add(doOptimize);
            wlInsCmd.Arguments.Add(installIds);

            wlInsCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                Wordlist.InstallSessionHost sessionHost = new Wordlist.InstallSessionHost(
                    globalOptions,
                    parseResult.GetValue(installList),
                    parseResult.GetValue(installAll),
                    parseResult.GetValue(installRecommended),
                    parseResult.GetValue(doOptimize),
                    parseResult.GetValue(installIds));
                Context.NewSessionHost(sessionHost);
            });

            wlCmd.Subcommands.Add(wlInsCmd);
#endif

            var removeList = new Option<bool>("--list", "-l") { Description = "Lists all installed wordlists" };
            var removeAll = new Option<bool>("--all", "-a") { Description = "Removes all installed wordlists" };
            var removeIds = new Argument<string[]>("wordlist") { Description = "Id of wordlists to remove, list of all installed wordlists could be found by --list option" };

            var wlRemCmd = new Command("remove", "Removes installed wordlists");
            wlRemCmd.Aliases.Add("r");
            wlRemCmd.Options.Add(removeList);
            wlRemCmd.Options.Add(removeAll);
            wlRemCmd.Arguments.Add(removeIds);

            wlRemCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                Wordlist.RemoveSessionHost sessionHost = new Wordlist.RemoveSessionHost(
                    globalOptions,
                    parseResult.GetValue(removeList),
                    parseResult.GetValue(removeAll),
                    parseResult.GetValue(removeIds));
                Context.NewSessionHost(sessionHost);
            });

            wlCmd.Subcommands.Add(wlRemCmd);

            var importId = new Option<string>("--id", "-i") { Description = "Determines the wordlist's unique id", Required = true };
            var importEnforce = new Option<bool>("--enforce", "-e") { Description = "Determines enforcement status of the wordlist. if it's true, it will block any operations if the word is found in the wordlist, but if set to false, it just shows a warning" };
            var importFile = new Argument<string>("file") { Description = "The text file to import" };

            var wlImpCmd = new Command("import", "Compiles and imports given file as wordlist");
            wlImpCmd.Options.Add(importId);
            wlImpCmd.Options.Add(importEnforce);
            wlImpCmd.Options.Add(doOptimize);
            wlImpCmd.Arguments.Add(importFile);

            wlImpCmd.SetAction(parseResult =>
            {
                var globalOptions = new GlobalOptions
                {
                    Verbose = parseResult.GetValue(verbose),
                    Quiet = parseResult.GetValue(quiet),
                    NoColor = parseResult.GetValue(noColor)
                };

                Wordlist.ImportSessionHost sessionHost = new Wordlist.ImportSessionHost(
                    globalOptions,
                    parseResult.GetValue(importId),
                    parseResult.GetValue(importEnforce),
                    parseResult.GetValue(doOptimize),
                    parseResult.GetValue(importFile));
                Context.NewSessionHost(sessionHost);
            });

            wlCmd.Subcommands.Add(wlImpCmd);

            return wlCmd;
        }
    }
}
