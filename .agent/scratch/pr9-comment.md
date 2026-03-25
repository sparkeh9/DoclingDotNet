Cheers for this @phillipmunn — cracking work on the layout postprocessor and page assembly port. We've had a proper look through and run it locally with the ONNX model, all 69 tests passing nicely.

We're going to merge this as-is, then push a follow-up commit on main to sort out a few bits we spotted:

1. The new `Assembled` and `Predictions` properties on `SegmentedPdfPageDto` need `[JsonIgnore(WhenWritingNull)]` — without it they serialise as null keys and break the existing contract tests.
2. Couple of null-safety tweaks — `page.Predictions` needs initialising before layout assignment, and `ParsePage` needs a null-conditional to avoid NREs when layout hasn't run.
3. `GroupCellsIntoRows` is duplicated between `LayoutPostprocessor` and `PageAssembleModel` (the bot caught this one too) — we'll pull it out into a shared utility.
4. We're also adding `dotnet test` to the CI workflow since it turns out that wasn't gated before!

Your implementation lines up well with the upstream Python `page_assemble_model.py`. The heuristic bits (`AbsorbTableContinuationRows`, `SplitMultiRowListItemClusters`) are a sound pragmatic shortcut — we'll mark them as temporary shims to be replaced once `TableStructureModel` gets ported properly.

Merging now 👍
