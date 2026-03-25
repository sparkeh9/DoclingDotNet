using System;
using System.Collections.Generic;
using System.Linq;
using DoclingDotNet.Models;

namespace DoclingDotNet.Algorithms.Spatial;

public static class CellRowGrouper
{
    public static List<List<PdfTextCellDto>> GroupCellsIntoRows(IEnumerable<PdfTextCellDto> cells)
    {
        var rows = new List<List<PdfTextCellDto>>();

        foreach (var cell in cells
            .OrderByDescending(item => item.Rect.ToBoundingBox().T)
            .ThenBy(item => item.Rect.ToBoundingBox().L))
        {
            var box = cell.Rect.ToBoundingBox();
            var centerY = (box.T + box.B) / 2;
            var height = Math.Max(1.0, box.Height);

            if (rows.Count == 0)
            {
                rows.Add([cell]);
                continue;
            }

            var currentRow = rows[^1];
            var rowCenterY = currentRow.Average(item =>
            {
                var rowBox = item.Rect.ToBoundingBox();
                return (rowBox.T + rowBox.B) / 2;
            });
            var rowHeight = Math.Max(
                1.0,
                currentRow.Average(item => Math.Max(1.0, item.Rect.ToBoundingBox().Height)));
            var tolerance = Math.Max(6.0, Math.Max(height, rowHeight) * 0.6);

            if (Math.Abs(centerY - rowCenterY) <= tolerance)
            {
                currentRow.Add(cell);
            }
            else
            {
                rows.Add([cell]);
            }
        }

        foreach (var row in rows)
        {
            row.Sort((left, right) => left.Rect.ToBoundingBox().L.CompareTo(right.Rect.ToBoundingBox().L));
        }

        return rows;
    }
}
