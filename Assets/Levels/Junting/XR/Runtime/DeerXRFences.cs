namespace XunJiYiDa.Levels.Junting.XR
{
    /// <summary>把實體柵欄對應到原版沙盤。無效的放置不改變棋盤。</summary>
    public sealed class DeerXRFences
    {
        public const int Rack = -1;
        private readonly DeerBoard board;
        private readonly int[] cells = new int[DeerBoard.Limit];

        public DeerXRFences(DeerBoard board)
        {
            this.board = board;
            for (var i = 0; i < cells.Length; i++)
                cells[i] = Rack;
        }

        public int CellFor(int fence) => cells[fence];

        /// <summary>這一格能不能放。起點、石頭、草澤和已有柵欄的格子都不行。</summary>
        public bool CanMove(int fence, int destination)
        {
            if (board.released || destination < Rack || destination >= DeerBoard.Width * DeerBoard.Height)
                return false;
            if (destination == Rack || destination == cells[fence])
                return true;
            var x = destination % DeerBoard.Width;
            var y = destination / DeerBoard.Width;
            return x != 0 && !board.Rock(x, y) && !board.Target(x, y) && !board.barriers.Contains(destination);
        }

        public bool TryMove(int fence, int destination)
        {
            if (!CanMove(fence, destination))
                return false;

            var previous = cells[fence];
            if (previous == destination)
                return true;

            // 先移掉舊格，讓五個欄位全用完時仍可移動既有柵欄。
            if (previous != Rack)
                board.Toggle(previous % DeerBoard.Width, previous / DeerBoard.Width);

            if (destination != Rack && !board.Toggle(destination % DeerBoard.Width, destination / DeerBoard.Width))
            {
                if (previous != Rack)
                    board.Toggle(previous % DeerBoard.Width, previous / DeerBoard.Width);
                return false;
            }

            cells[fence] = destination;
            return true;
        }
    }
}
