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

        public bool TryMove(int fence, int destination)
        {
            if (board.released || destination < Rack || destination >= DeerBoard.Width * DeerBoard.Height)
                return false;

            var previous = cells[fence];
            if (previous == destination)
                return true;

            if (destination != Rack)
            {
                var x = destination % DeerBoard.Width;
                var y = destination / DeerBoard.Width;
                if (x == 0 || board.Rock(x, y) || board.Target(x, y) || board.barriers.Contains(destination))
                    return false;
            }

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
