# PR 9 Post-Merge Fix List

After merging PR 9 ("Early Support for Layout Processing" by phillipmunn), apply these fixes on `main`.

---

## Critical Fixes (Must Apply)

### 1. JSON Serialization Contract Break
**File:** `dotnet/src/DoclingDotNet/Models/SegmentedPdfPageDto.cs`
**Problem:** New `Assembled` and `Predictions` properties break the `SegmentedPdfPageDtoContractTests` round-trip test — they serialize as `null` in JSON where the ground truth has no such keys.
**Fix:** Add `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` to both properties.

```diff
+    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
     public AssembledUnit? Assembled { get; set; }

+    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
     public DoclingPagePredictions? Predictions { get; set; }
```

### 2. NullReferenceException in Pipeline
**File:** `dotnet/src/DoclingDotNet/Pipeline/DoclingPdfConversionRunner.cs`
**Problem:** `page.Predictions` is null when layout results are assigned, causing NRE.
**Fix:** Initialize `Predictions` before assigning `Layout`:

```diff
+    page.Predictions ??= new DoclingPagePredictions();
     page.Predictions.Layout = layoutResult;
```

### 3. NullReferenceException in PageAssembleModel
**File:** `dotnet/src/DoclingDotNet/Algorithms/PageAssemble/PageAssembleModel.cs`  
**Problem:** `page.Predictions.Layout?.Clusters` can throw when `Predictions` is null.
**Fix:** Use null-conditional on `Predictions`:

```diff
-    if (page.Predictions.Layout?.Clusters == null) return;
+    if (page.Predictions?.Layout?.Clusters == null) return;
```

---

## Bot-Recommended Fixes (Gemini Code Assist)

### 4. [HIGH] Duplicate `GroupCellsIntoRows` Method
**Files:**
- `dotnet/src/DoclingDotNet/Algorithms/Layout/LayoutPostprocessor.cs` (lines 567–612)
- `dotnet/src/DoclingDotNet/Algorithms/PageAssemble/PageAssembleModel.cs` (lines 212–255)

**Problem:** Identical `GroupCellsIntoRows(List<PdfTextCellDto>)` method is copy-pasted in both files. Maintenance risk — updating one without the other introduces bugs.
**Fix:** Extract into a shared utility class (e.g., `DoclingDotNet.Algorithms.Spatial.CellRowGrouper` or add to an existing spatial utility).

### 5. [MEDIUM] Missing `System.Linq` Using Directive
**File:** `dotnet/src/DoclingDotNet/Export/TextExporter.cs`
**Problem:** PR removed `using System.Linq;` but the file still uses LINQ methods (`Average`, `Select`, `Where`, etc.). It compiles because of implicit global usings, but the explicit directive improves clarity.
**Fix:** Restore `using System.Linq;` in the using block.

---

## Infrastructure / Housekeeping

### 6. Add `dotnet test` to CI Workflow
**File:** `.github/workflows/build-and-test.yml`
**Problem:** CI runs build + smoke + parity but never runs `dotnet test`. The 69 unit tests (including contract and semantics tests) are not gated.
**Fix:** Add a test step after build:

```yaml
      - name: Run unit tests
        run: dotnet test dotnet/DoclingDotNet.slnx --configuration Release --no-build
```

### 7. Add `model.onnx` to `.gitignore`
**File:** `.gitignore`
**Problem:** The 158MB ONNX layout model in `dotnet/tests/DoclingDotNet.Tests/Assets/` is not gitignored. The `SkipIfModelNotDownloaded` test attribute handles CI gracefully, but someone could accidentally commit the binary.
**Fix:** Add to `.gitignore`:

```
# Large ONNX models (downloaded on demand for local testing)
dotnet/tests/**/Assets/model.onnx
```

### 8. Clean Up Temp Files
**Files:** `pr9.json`, `pr9.patch`, `test_error_final2.txt`
**Problem:** Leftover artifacts from PR review session. Untracked but cluttering the workspace.
**Fix:** Delete them.

---

## Architectural Notes (Not Blocking, For Documentation)

### 9. Document Heuristic Shims as Temporary
**Methods:**
- `LayoutPostprocessor.AbsorbTableContinuationRows()` — .NET-only, not in upstream Python
- `LayoutPostprocessor.SplitMultiRowListItemClusters()` — .NET-only, not in upstream Python

**Context:** These bypass needing the `TableStructureModel` ML model. They are "quick win" heuristics that should be replaced when the real model is ported.
**Action:** Log in `docs/operations/progress.md` as temporary shims. When `TableStructureModel` is ported, these methods should be removed and the LayoutPostprocessor should match upstream 1:1.
