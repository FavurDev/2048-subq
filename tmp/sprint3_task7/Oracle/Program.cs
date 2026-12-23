// Throwaway offline replay oracle for Sprint 3 Task 7 live verification.
// NOT a product utility: never part of The2048.sln, never committed.
// It replays The2048.Core.GameState with the same seed and key tokens as the
// running app to predict boards, scores, merges, achievements and game over.
// It REFUSES to use the real %LOCALAPPDATA%\the2048\highscore.txt path and only
// ever touches the --highscore copy path.

using System.Globalization;
using System.Text;
using The2048.Core;

namespace Oracle;

internal static class Program
{
    private const string DirectionOrder = "Left,Right,Up,Down";

    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("USAGE Oracle <search|plan|replay> --highscore <path> [--seed <int>] [--keys \"...\"] [--keys-file <path>] [--continue-to-game-over] [--max-seed <int>] [--max-moves <int>] [--min-moves <int>] [--min-first-merge <int>] [--max-first-merge <int>]");
            return 2;
        }

        string mode = args[0];
        Dictionary<string, string?> options = ParseOptions(args);
        string? highscore = Get(options, "--highscore");
        if (highscore is null)
        {
            Console.WriteLine("USAGE ERROR: --highscore <path> is required");
            return 2;
        }

        string resolvedHighscore = Path.GetFullPath(highscore);
        string resolvedReal = Path.GetFullPath(Score.DefaultHighScorePath);
        if (string.Equals(resolvedHighscore, resolvedReal, StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("REFUSING to use the real high-score file: " + resolvedHighscore);
            return 3;
        }

        string? outPath = Get(options, "--out");
        TextWriter? fileWriter = null;
        TextWriter originalOut = Console.Out;
        if (outPath is not null)
        {
            fileWriter = new StreamWriter(Path.GetFullPath(outPath), append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Console.SetOut(new TeeTextWriter(originalOut, fileWriter));
        }

        try
        {
            return mode switch
            {
                "search" => RunSearch(options, resolvedHighscore),
                "plan" => RunPlan(options, resolvedHighscore),
                "replay" => RunReplay(options, resolvedHighscore),
                _ => UnknownMode(mode),
            };
        }
        catch (UsageException ex)
        {
            Console.WriteLine("USAGE ERROR: " + ex.Message);
            return 2;
        }
        catch (UnknownTokenException ex)
        {
            Console.WriteLine("ERROR unknown token " + ex.Token);
            return 5;
        }
        finally
        {
            Console.Out.Flush();
            if (fileWriter is not null)
            {
                Console.SetOut(originalOut);
                fileWriter.Dispose();
            }
        }
    }

    private sealed class TeeTextWriter : TextWriter
    {
        private readonly TextWriter _first;
        private readonly TextWriter _second;

        public TeeTextWriter(TextWriter first, TextWriter second)
        {
            _first = first;
            _second = second;
        }

        public override Encoding Encoding => _first.Encoding;

        public override void Write(char value)
        {
            _first.Write(value);
            _second.Write(value);
        }

        public override void Write(string? value)
        {
            _first.Write(value);
            _second.Write(value);
        }

        public override void WriteLine(string? value)
        {
            _first.WriteLine(value);
            _second.WriteLine(value);
        }

        public override void Flush()
        {
            _first.Flush();
            _second.Flush();
        }
    }

    private static int UnknownMode(string mode)
    {
        Console.WriteLine("USAGE ERROR: unknown mode " + mode);
        return 2;
    }

    private static Dictionary<string, string?> ParseOptions(string[] args)
    {
        var options = new Dictionary<string, string?>(StringComparer.Ordinal);
        for (int i = 1; i < args.Length; i++)
        {
            string token = args[i];
            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            if (token == "--continue-to-game-over")
            {
                options[token] = "true";
                continue;
            }

            if (i + 1 < args.Length)
            {
                options[token] = args[i + 1];
                i++;
            }
            else
            {
                options[token] = null;
            }
        }

        return options;
    }

    private static string? Get(Dictionary<string, string?> options, string name)
    {
        return options.TryGetValue(name, out string? value) ? value : null;
    }

    private static int GetInt(Dictionary<string, string?> options, string name, int fallback)
    {
        string? text = Get(options, name);
        if (text is null)
        {
            return fallback;
        }

        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            throw new UsageException(name + " must be an integer");
        }

        return parsed;
    }

    private static GameState CreateState(int seed, string highscorePath)
    {
        return new GameState(
            highScorePath: highscorePath,
            random: new SystemRandomSource(seed),
            twist: null,
            startNewGame: true);
    }

    private static Direction? ChooseDirection(GameState state)
    {
        Direction[] order = { Direction.Down, Direction.Left, Direction.Up, Direction.Right };
        Direction? best = null;
        int bestMergeCount = int.MaxValue;

        foreach (Direction d in order)
        {
            MoveResult preview = state.Board.Slide(d);
            if (!preview.BoardChanged)
            {
                continue;
            }

            int mergeCount = preview.Merges.Count;
            if (mergeCount < bestMergeCount)
            {
                best = d;
                bestMergeCount = mergeCount;
            }
        }

        return best;
    }

    private static bool IsDirection(Direction? direction)
    {
        return direction is not null;
    }

    private static int RunSearch(Dictionary<string, string?> options, string highscorePath)
    {
        int maxSeed = GetInt(options, "--max-seed", 200);
        int maxMoves = GetInt(options, "--max-moves", 2000);
        int minMoves = GetInt(options, "--min-moves", 20);
        int minFirstMerge = GetInt(options, "--min-first-merge", 5);
        int maxFirstMerge = GetInt(options, "--max-first-merge", 15);

        string? originalHighScoreText = File.Exists(highscorePath) ? File.ReadAllText(highscorePath) : null;
        var accepted = new List<(int Moves, int Seed)>();

        for (int seed = 1; seed <= maxSeed; seed++)
        {
            ResetCopy(highscorePath, originalHighScoreText);
            GameState state = CreateState(seed, highscorePath);
            int[,] startGrid = state.Board.Grid;
            bool initialOk = CountNonZero(startGrid) == 2 && AllNonZeroEqual(startGrid, 2);

            int moves = 0;
            int firstMergeStep = -1;
            int firstUnlockStep = -1;
            string firstUnlockNames = "-";
            bool illegalInFirst10 = false;

            while (moves < maxMoves && !state.IsGameOver)
            {
                Direction? direction = ChooseDirection(state);
                if (!IsDirection(direction))
                {
                    break;
                }

                bool moved = state.Move(direction!.Value);
                moves++;
                if (moved)
                {
                    int mergeCount = state.LastMoveResult!.Merges.Count;
                    if (firstMergeStep == -1 && mergeCount > 0)
                    {
                        firstMergeStep = moves;
                    }

                    if (firstUnlockStep == -1 && state.LastUnlockedAchievements.Count > 0)
                    {
                        firstUnlockStep = moves;
                        firstUnlockNames = string.Join(";", state.LastUnlockedAchievements);
                    }
                }

                if (moves <= 10 && IllegalNext(state) != "-")
                {
                    illegalInFirst10 = true;
                }
            }

            bool reachedGameOver = state.IsGameOver;
            bool isAccepted = reachedGameOver
                && initialOk
                && firstMergeStep >= minFirstMerge && firstMergeStep <= maxFirstMerge
                && firstUnlockStep == firstMergeStep
                && firstUnlockNames == "First Merge"
                && moves >= minMoves && moves <= maxMoves
                && illegalInFirst10;

            Console.WriteLine(
                "SEED " + seed
                + " | moves=" + moves
                + " | gameOver=" + reachedGameOver
                + " | initialOk=" + initialOk
                + " | firstMergeStep=" + firstMergeStep
                + " | firstUnlockStep=" + firstUnlockStep
                + " | firstUnlockNames=" + firstUnlockNames
                + " | illegalInFirst10=" + illegalInFirst10
                + " | accepted=" + isAccepted);

            if (isAccepted)
            {
                accepted.Add((moves, seed));
            }
        }

        if (accepted.Count == 0)
        {
            Console.WriteLine("NO_ACCEPTED_SEED");
            return 4;
        }

        var best = accepted.OrderBy(item => item.Moves).ThenBy(item => item.Seed).First();
        Console.WriteLine("CHOSEN_SEED " + best.Seed + " | moves=" + best.Moves);
        return 0;
    }

    private static void ResetCopy(string path, string? originalText)
    {
        if (originalText is null)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        else
        {
            File.WriteAllText(path, originalText);
        }
    }

    private static int RunPlan(Dictionary<string, string?> options, string highscorePath)
    {
        int seed = RequireSeed(options);
        int maxMoves = GetInt(options, "--max-moves", 2000);
        GameState state = CreateState(seed, highscorePath);

        Console.WriteLine(
            "START | seed=" + seed
            + " | highscorePath=" + state.HighScorePath
            + " | board=" + PrintBoard(state.Board.Grid)
            + " | score=" + state.CurrentScore
            + " | best=" + state.HighScore
            + " | gameOver=" + state.IsGameOver
            + " | legalNext=" + LegalNext(state)
            + " | illegalNext=" + IllegalNext(state));

        var keys = new List<string>();
        while (!state.IsGameOver && keys.Count < maxMoves)
        {
            Direction? direction = ChooseDirection(state);
            if (!IsDirection(direction))
            {
                break;
            }

            keys.Add(direction!.Value.ToString());
            state.Move(direction.Value);
        }

        Console.WriteLine("PLAN_MOVES " + keys.Count + " | GAME_OVER " + state.IsGameOver);
        Console.WriteLine("PLAN_KEYS " + string.Join(" ", keys));
        return 0;
    }

    private static int RunReplay(Dictionary<string, string?> options, string highscorePath)
    {
        int seed = RequireSeed(options);
        int maxMoves = GetInt(options, "--max-moves", 2000);
        bool continueToGameOver = Get(options, "--continue-to-game-over") == "true";

        List<string> tokens = ReadTokens(options);
        GameState state = CreateState(seed, highscorePath);

        Console.WriteLine(
            "START | seed=" + seed
            + " | highscorePath=" + state.HighScorePath
            + " | board=" + PrintBoard(state.Board.Grid)
            + " | score=" + state.CurrentScore
            + " | best=" + state.HighScore
            + " | gameOver=" + state.IsGameOver
            + " | legalNext=" + LegalNext(state)
            + " | illegalNext=" + IllegalNext(state));

        Console.WriteLine("TOTAL_TOKENS " + tokens.Count);

        var allTokens = new List<string>(tokens);
        int step = 0;
        int executed = 0;
        foreach (string token in tokens)
        {
            step++;
            executed++;
            bool shouldBreak = ReplayToken(state, token, step);
            if (shouldBreak)
            {
                // Escape terminates the replay; later tokens in the list are not executed.
                break;
            }
        }

        if (continueToGameOver && !state.IsGameOver)
        {
            int appended = 0;
            while (!state.IsGameOver && appended < maxMoves)
            {
                Direction? direction = ChooseDirection(state);
                if (!IsDirection(direction))
                {
                    break;
                }

                string token = direction!.Value.ToString();
                allTokens.Add(token);
                step++;
                appended++;
                ReplayToken(state, token, step);
            }
        }

        Console.WriteLine(
            "FINAL | board=" + PrintBoard(state.Board.Grid)
            + " | score=" + state.CurrentScore
            + " | best=" + state.HighScore
            + " | moves=" + state.MoveCount
            + " | gameOver=" + state.IsGameOver
            + " | unlocked=" + AllUnlocked(state));

        Console.WriteLine("FULL_KEYS " + string.Join(" ", allTokens));
        _ = executed;
        return 0;
    }

    private static bool ReplayToken(GameState state, string token, int step)
    {
        if (TryMapDirection(token, out Direction direction))
        {
            bool moved = state.Move(direction);
            if (moved)
            {
                string merges = state.LastMoveResult!.Merges.Count == 0
                    ? "-"
                    : string.Join(";", state.LastMoveResult.Merges.Select(m => m.Row + "," + m.Col + "=" + m.Value));
                string spawn = state.LastMoveResult.SpawnedTileInfo is { } s
                    ? s.Row + "," + s.Col + "=" + s.Value
                    : "-";
                string unlocked = state.LastUnlockedAchievements.Count == 0
                    ? "-"
                    : string.Join(";", state.LastUnlockedAchievements);
                Console.WriteLine(StepLine(step, token, "legal", state, merges, spawn, unlocked));
            }
            else
            {
                Console.WriteLine(StepLine(step, token, "illegal", state, "-", "-", "-"));
            }

            return false;
        }

        if (token == "U" || token == "Ctrl+Z" || token == "Control+Z")
        {
            bool undone = state.Undo();
            Console.WriteLine(StepLine(step, token, undone ? "undo" : "undo-empty", state, "-", "-", "-"));
            return false;
        }

        if (token == "R")
        {
            if (state.IsGameOver)
            {
                state.StartNewGame();
                Console.WriteLine(StepLine(step, token, "restart", state, "-", "-", "-"));
            }
            else
            {
                Console.WriteLine(StepLine(step, token, "restart-ignored", state, "-", "-", "-"));
            }

            return false;
        }

        if (token == "Escape")
        {
            Console.WriteLine(StepLine(step, token, "quit", state, "-", "-", "-"));
            return true;
        }

        throw new UnknownTokenException(token);
    }

    private static string StepLine(
        int step,
        string token,
        string result,
        GameState state,
        string merges,
        string spawn,
        string unlocked)
    {
        return "STEP " + step
            + " | key=" + token
            + " | result=" + result
            + " | board=" + PrintBoard(state.Board.Grid)
            + " | score=" + state.CurrentScore
            + " | best=" + state.HighScore
            + " | moves=" + state.MoveCount
            + " | gameOver=" + state.IsGameOver
            + " | merges=" + merges
            + " | spawn=" + spawn
            + " | unlocked=" + unlocked
            + " | illegalNext=" + IllegalNext(state);
    }

    private static int RequireSeed(Dictionary<string, string?> options)
    {
        string? seedText = Get(options, "--seed");
        if (seedText is null || !int.TryParse(seedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed))
        {
            throw new UsageException("--seed <int> is required");
        }

        return seed;
    }

    private static List<string> ReadTokens(Dictionary<string, string?> options)
    {
        string? keys = Get(options, "--keys");
        string? keysFile = Get(options, "--keys-file");
        if (keys is null && keysFile is null)
        {
            throw new UsageException("--keys or --keys-file is required");
        }

        string raw = keys ?? File.ReadAllText(keysFile!);
        var tokens = new List<string>();
        foreach (string part in raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            tokens.Add(part);
        }

        foreach (string token in tokens)
        {
            if (!IsKnownToken(token))
            {
                throw new UnknownTokenException(token);
            }
        }

        return tokens;
    }

    private static bool IsKnownToken(string token)
    {
        return TryMapDirection(token, out _)
            || token == "U"
            || token == "Ctrl+Z"
            || token == "Control+Z"
            || token == "R"
            || token == "Escape";
    }

    private static bool TryMapDirection(string token, out Direction direction)
    {
        switch (token)
        {
            case "Left":
                direction = Direction.Left;
                return true;
            case "Right":
                direction = Direction.Right;
                return true;
            case "Up":
                direction = Direction.Up;
                return true;
            case "Down":
                direction = Direction.Down;
                return true;
            default:
                direction = Direction.Left;
                return false;
        }
    }

    private static string PrintBoard(int[,] grid)
    {
        var rows = new List<string>(4);
        for (int row = 0; row < 4; row++)
        {
            rows.Add(grid[row, 0] + "," + grid[row, 1] + "," + grid[row, 2] + "," + grid[row, 3]);
        }

        return string.Join("/", rows);
    }

    private static int CountNonZero(int[,] grid)
    {
        int count = 0;
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                if (grid[row, col] != 0)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static bool AllNonZeroEqual(int[,] grid, int value)
    {
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                int cell = grid[row, col];
                if (cell != 0 && cell != value)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static string IllegalNext(GameState state)
    {
        Direction[] order = { Direction.Left, Direction.Right, Direction.Up, Direction.Down };
        var illegal = new List<string>();
        foreach (Direction d in order)
        {
            if (!state.Board.Slide(d).BoardChanged)
            {
                illegal.Add(d.ToString());
            }
        }

        return illegal.Count == 0 ? "-" : string.Join(",", illegal);
    }

    private static string LegalNext(GameState state)
    {
        Direction[] order = { Direction.Left, Direction.Right, Direction.Up, Direction.Down };
        var legal = new List<string>();
        foreach (Direction d in order)
        {
            if (state.Board.Slide(d).BoardChanged)
            {
                legal.Add(d.ToString());
            }
        }

        return legal.Count == 0 ? "-" : string.Join(",", legal);
    }

    private static string AllUnlocked(GameState state)
    {
        var names = new List<string>();
        foreach (AchievementDefinition definition in state.Achievements.Definitions)
        {
            if (state.Achievements.IsUnlocked(definition.Name))
            {
                names.Add(definition.Name);
            }
        }

        return names.Count == 0 ? "-" : string.Join(";", names);
    }

    private sealed class UsageException : Exception
    {
        public UsageException(string message)
            : base(message)
        {
        }
    }

    private sealed class UnknownTokenException : Exception
    {
        public UnknownTokenException(string token)
        {
            Token = token;
        }

        public string Token { get; }
    }
}
