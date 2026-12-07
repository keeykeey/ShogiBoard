using System;
using System.Linq;
using ShogiBoard.Models;

namespace ShogiBoard.Services;

public interface IPositionAnalysisService
{
    void InitGameState(GameState gameState, bool inAGame, bool playerIsBlack, bool blackCanMovePiece);
    void Init9DimBoardData(GameState gameState);
    void SetBoardData(GameState gameState, string sfenBoardText);
    bool TryApplyBoardDataNext(IPosition from, IPosition to, bool reverse, GameState state);
    bool TryApplyBoardDataPrev(IPosition from, IPosition to, bool reversed, string pieceTaked, GameState state);
    void InitPieceStand(GameState gameState);
    bool IsValidMove(IPosition from, IPosition to, GameState gameState);
    bool IsSamePosition(IPosition from, IPosition to);
    bool IsSamePlayersPiece(IPosition from, IPosition to, GameState gameState);
    bool CanPromote(Tile fromTileRank, Tile destTileRank, GameState state);
}

public class PositionAnalysisService : IPositionAnalysisService
{
    private const string startPos9Dim = "lnsgkgsnl/1r5b1/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL";
    private int BlackPromotionLine { get; set; } = 3;
    private int WhitePromotionLine { get; set; } = 7;

    public void InitGameState(GameState gameState, bool inAGame, bool playerIsBlack, bool blackCanMovePiece)
    {
        gameState.InAGame = inAGame;
        gameState.PlayerIsBlack = playerIsBlack;
        gameState.BlackCanMovePiece = blackCanMovePiece;
        Init9DimBoardData(gameState);
        InitPieceStand(gameState);
    }

    public void Init9DimBoardData(GameState gameState)
    {
        SetBoardData(gameState, startPos9Dim);
    }

    public void SetBoardData(GameState gameState, string sfenBoardText)
    {
        for (int i = 0, file = gameState.Board.NFile, rank = 1 ; i < sfenBoardText.Length; ++i )
        {
            char ch = sfenBoardText[i];
            if (ch == '/')
            {
                file = gameState.Board.NFile;
                ++rank;
                if (gameState.Board.NRank < rank)
                {
                    throw new Exception($"Got too many '/' for the board length");
                }
                continue;
            }
            else if (ch == '+')
            {
                string s = sfenBoardText.Substring(i, 2);
                if (!IsValidPieceChar(s[1]))
                {
                    throw new Exception($"Unexpected character at position ({i + 1}) from {sfenBoardText}. Got {s[1]}");
                };
                gameState.Board.Set(file: file, rank: rank, piece: s);
                i += 1;
                --file;
            }
            else if (int.TryParse(ch.ToString(), out var n))
            {
                if (n < 0 || file < n) throw new Exception($"Unexpected character at position ({i}) from {sfenBoardText}. Got {n}");

                for (int _n = 0; _n < n; _n++)
                {
                    gameState.Board.Set(file: file - _n, rank: rank, piece: string.Empty);
                }

                file -= n;
            }
            else if (IsValidPieceChar(ch))
            {
                gameState.Board.Set(file: file, rank: rank, piece: ch.ToString());
                --file;
            }
            else
            {
                throw new Exception($"Unexpected character at position ({i}) from {sfenBoardText}. Got ({ch})");
            }

            if (gameState.Board.NFile < file - 1)
            {
                throw new Exception($"Too long width({file}) for the board(rank: {gameState.Board.NRank}, file: {gameState.Board.NFile}). (index: {i}, ch: {ch})");
            }
        }
    }

    public bool IsValidMove(IPosition from, IPosition to, GameState gameState)
    {
        if (to is not Tile) return false;

        if (from is Tile tile)
        {
            string fpiece = gameState.Board.Get(rank: tile.Ranks, file: tile.Files);
            if (WhiteOwns(fpiece) == gameState.BlackCanMovePiece) return false;
            if (fpiece.Length < 1) throw new Exception("fpiece has no value");

            IMovement movement = PieceMovementFactory.Get(fpiece);
            bool moveLong = movement is LanceMovement || movement is BishopMovement || movement is RookMovement || movement is HorseMovement || movement is DragonMovement;
            bool foundPieceBefore = false;
            foreach (Tile? dest in movement.Dest(tile))
            {
                if (dest is Tile t)
                {
                    if (t.Equals(to) && !foundPieceBefore) return true;
                    if (gameState.Board.Get(rank: t.Ranks, file: t.Files).Length > 0 && moveLong)
                    {
                        foundPieceBefore = true;
                    }
                    continue;
                }
                foundPieceBefore = false;
            }
            return false;
        }
        else if (from is PieceStandPosition psp)
        {
            if (WhiteOwns(psp.PieceChar) == gameState.BlackCanMovePiece) return false;
            IMovement movement = PieceMovementFactory.Get(psp.PieceChar);
            foreach (Tile? t in movement.Dest(psp))
            {
                if (t == null) continue;
                if (t.Equals(to)) return true;
            }
            return false;
        }
        else
        {
            throw new ArgumentException($"Unexpected typeof from ({from.GetType()})");
        }
    }

    public bool IsSamePosition(IPosition from, IPosition to)
    {
        return from.Equals(to);
    }

    public bool IsSamePlayersPiece(IPosition from, IPosition to, GameState gameState)
    {
        // string tpiece = gameState.Board.Get(rank: to.Ranks, file: to.Files);
        string fromPiece;
        string toPiece;
        if (from is Tile fromTile1 && to is Tile toTile1)
        {
            fromPiece = gameState.Board.Get(rank: fromTile1.Ranks, file: fromTile1.Files);
            toPiece = gameState.Board.Get(rank: toTile1.Ranks, file: toTile1.Files);
        }
        else if (from is PieceStandPosition fromPsp2 && to is Tile toTile2)
        {
            fromPiece = fromPsp2.PieceChar;
            toPiece = gameState.Board.Get(rank: toTile2.Ranks, file: toTile2.Files);
        }
        else if (from is Tile fromTile3 && to is PieceStandPosition toPsp3)
        {
            fromPiece = gameState.Board.Get(rank: fromTile3.Ranks, file: fromTile3.Files);
            toPiece = toPsp3.PieceChar;
        }
        else if (from is PieceStandPosition fromPsp4 && to is PieceStandPosition toPsp4)
        {
            fromPiece = fromPsp4.PieceChar;
            toPiece = toPsp4.PieceChar;
        }
        else
        {
            throw new ArgumentException("Got unexpected type of From");
        }

        int fplen = fromPiece.Length;
        int tplen = toPiece.Length;

        if (fplen == 0 || tplen == 0) return false;
        if (fplen < 0 || tplen < 0 || fplen > 2 || tplen > 2)
        {
            // it is believed that this exception never raises because IPosition(Tile & PieceStandPosition) rejects unexpected piece string
            throw new Exception($"Unexpected Length of piece Length({fplen}, {tplen}, {fplen}, {tplen})");
        }

        char fpchar = fplen == 1 ? fromPiece[0] : fromPiece[1];
        char tpchar = tplen == 1 ? toPiece[0] : toPiece[1];

        return char.IsLower(tpchar) == char.IsLower(fpchar);

    }

    // TODO: accept 'flip' argument and handle flip-piece movement
    public bool TryApplyBoardDataNext(IPosition from, IPosition to, bool reverse, GameState state)
    {
        if (from is Tile fromTile1 && to is Tile toTile1)
        {
            string _piece = state.Board.Get(rank: fromTile1.Ranks, file: fromTile1.Files);
            if (!PieceReversable(_piece) && reverse) return false;
            string movingPiece = reverse ? ReversePiece(_piece) : _piece;
            // piece may reverse. so don't return if IsSamePosition() is true.
            string pieceToBeTaken = IsSamePosition(fromTile1, toTile1) ? string.Empty : state.Board.Get(rank: toTile1.Ranks, file: toTile1.Files);
            state.Board.Set(rank: fromTile1.Ranks, file: fromTile1.Files, string.Empty);
            state.Board.Set(rank: toTile1.Ranks, file: toTile1.Files, piece: movingPiece);
            if (WhiteOwns(pieceToBeTaken))
            {
                state.BlackPieceStand.Add(pieceToBeTaken.Replace("+", "").ToUpper());
            }
            else if (BlackOwns(pieceToBeTaken))
            {
                state.WhitePieceStand.Add(pieceToBeTaken.Replace("+", "").ToLower());
            }
        }
        else if (from is Tile fromTile2 && to is PieceStandPosition toPsp2)
        {
            string movingPiece = state.Board.Get(rank: fromTile2.Ranks, file: fromTile2.Files);
            state.Board.Set(rank: fromTile2.Ranks, file: fromTile2.Files, string.Empty);
            if (toPsp2.IsBlack)
            {
                state.BlackPieceStand.Add(movingPiece.Replace("+", "").ToUpper());
            }
            else if (!toPsp2.IsBlack)
            {
                state.WhitePieceStand.Add(movingPiece.Replace("+", "").ToLower());
            }
        }
        else if (from is PieceStandPosition fromPsp3 && to is Tile toTile3)
        {
            if (state.Board.Get(rank: toTile3.Ranks, file: toTile3.Files) != string.Empty)
            {
                return false;
            }

            state.Board.Set(rank: toTile3.Ranks, file: toTile3.Files, fromPsp3.PieceChar);
            if (BlackOwns(fromPsp3.PieceChar))
            {
                state.BlackPieceStand.Remove(fromPsp3.PieceChar);
            }
            else if (WhiteOwns(fromPsp3.PieceChar))
            {
                state.WhitePieceStand.Remove(fromPsp3.PieceChar);
            }
        }
        else if (from is PieceStandPosition fromPsp4 && to is PieceStandPosition toPsp4)
        {
            if (fromPsp4.IsBlack == toPsp4.IsBlack) return false;
            string movingPiece = fromPsp4.PieceChar;
            if (toPsp4.IsBlack)
            {
                state.WhitePieceStand.Remove(movingPiece);
                state.BlackPieceStand.Add(movingPiece.Replace("+", "").ToUpper());
            }
            else if (!toPsp4.IsBlack)
            {
                state.BlackPieceStand.Remove(movingPiece);
                state.WhitePieceStand.Add(movingPiece.Replace("+", "").ToLower());
            }
        }
        else
        {
            throw new Exception("Unexpected Operation");
        }

        NextTurn(state);

        return true;
    }

    public bool TryApplyBoardDataPrev(IPosition from, IPosition to, bool reversed, string pieceTaked, GameState state)
    {
        if (from is Tile fromTile1 && to is Tile toTile1)
        {
            string _piece = state.Board.Get(rank: fromTile1.Ranks, file: fromTile1.Files);
            if (!PieceReversable(_piece) && reversed) return false;
            string movingPiece = reversed ? ReversePiece(_piece) : _piece;
            state.Board.Set(rank: fromTile1.Ranks, file: fromTile1.Files, piece: pieceTaked);
            state.Board.Set(rank: toTile1.Ranks, file: toTile1.Files, movingPiece);
            if (WhiteOwns(pieceTaked))
            {
                state.BlackPieceStand.Remove(pieceTaked.Replace("+", "").ToUpper());
            }
            else if (BlackOwns(pieceTaked))
            {
                state.WhitePieceStand.Remove(pieceTaked.Replace("+", "").ToLower());
            }
        }
        else if (from is Tile fromTile2 && to is PieceStandPosition toPsp2)
        {
            state.Board.Set(rank: fromTile2.Ranks, file: fromTile2.Files, string.Empty);
            if (BlackOwns(toPsp2.PieceChar))
            {
                state.BlackPieceStand.Add(toPsp2.PieceChar);
            }
            else if (WhiteOwns(toPsp2.PieceChar))
            {
                state.WhitePieceStand.Add(toPsp2.PieceChar);
            }
        }
        else if (from is PieceStandPosition fromPsp3 && to is Tile toTile3)
        {
            if (state.Board.Get(rank: toTile3.Ranks, file: toTile3.Files) != string.Empty)
            {
                throw new Exception("Unexpected Board state. Can't move Piece to a Tile which has a piece");
            }

            string movingPiece = reversed ? ReversePiece(fromPsp3.PieceChar) : fromPsp3.PieceChar;
            if (fromPsp3.IsBlack)
            {
                state.BlackPieceStand.Remove(fromPsp3.PieceChar);
                state.Board.Set(rank: toTile3.Ranks, file: toTile3.Files, movingPiece);
            }
            else if (!fromPsp3.IsBlack)
            {
                state.WhitePieceStand.Remove(fromPsp3.PieceChar);
                state.Board.Set(rank: toTile3.Ranks, file: toTile3.Files, movingPiece);
            }
        }
        else if (from is PieceStandPosition fromPsp4 && to is PieceStandPosition toPsp4)
        {
            if (fromPsp4.IsBlack == toPsp4.IsBlack) return false;
            string movingPiece = fromPsp4.PieceChar;
            if (toPsp4.IsBlack)
            {
                state.WhitePieceStand.Remove(movingPiece);
                state.BlackPieceStand.Add(movingPiece.Replace("+", "").ToUpper());
            }
            else if (!toPsp4.IsBlack)
            {
                state.BlackPieceStand.Remove(movingPiece);
                state.WhitePieceStand.Add(movingPiece.Replace("+", "").ToLower());
            }
        }
        else
        {
            throw new Exception("Unexpected Operation");
        }

        NextTurn(state);

        return true;
    }

    public void InitPieceStand(GameState gameState)
    {
        foreach (var p in gameState.BlackPieceStand.Data.ToList())
        {
            gameState.BlackPieceStand.Data.Remove(p);
        }
        foreach (var p in gameState.WhitePieceStand.Data.ToList())
        {
            gameState.WhitePieceStand.Data.Remove(p);
        }
    }

    private static void NextTurn(GameState gs)
    {
        gs.BlackCanMovePiece = !gs.BlackCanMovePiece;
    }

    private static bool IsValidPieceChar(char ch)
    {
        return ch switch
        {
            'p' or 'l' or 'n' or 's' or 'g' or 'k' or 'b' or 'r' => true,
            'P' or 'L' or 'N' or 'S' or 'G' or 'K' or 'B' or 'R' => true,
            _ => false
        };
    }

    public void SetPromotionLine(int bpl, int wpl)
    {
        BlackPromotionLine = bpl;
        WhitePromotionLine = wpl;
    }

    public bool CanPromote(Tile from, Tile to, GameState gs)
    {
        string p = gs.Board.Get(rank: from.Ranks, file: from.Files) ?? " ";
        if (BlackOwns(p) && p[0] != '+')
        {
            return (from.Ranks <= BlackPromotionLine) || (to.Ranks <= BlackPromotionLine);
        }
        else if (WhiteOwns(p) && p[0] != '+')
        {
            return (from.Ranks >= WhitePromotionLine) || (to.Ranks >= WhitePromotionLine);
        }
        else
        {
            return false;
        }
    }

    private static bool BlackOwns(string piece)
    {
        if (piece == string.Empty) return false;
        return char.IsUpper(piece[0]) || (piece.Length == 2 && piece[0].Equals('+') && char.IsUpper(piece[1]));
    }

    private static bool WhiteOwns(string piece)
    {
        if (piece == string.Empty) return false;
        return char.IsLower(piece[0]) || (piece.Length == 2 && piece[0].Equals('+') && char.IsLower(piece[1]));
    }

    private static string ReversePiece(string piece)
    {
        if (piece.Length > 1 && piece[0].Equals('+')) return piece.Replace("+", "");
        if (piece.Length == 1 && !piece[0].Equals('+')) return $"+{piece}";

        throw new ArgumentException($"Unexpected piece string format ({piece})");
    }

    private static bool PieceReversable(string piece)
    {
        return piece != "K" && piece != "k" && piece != "G" && piece != "g";
    }
}
