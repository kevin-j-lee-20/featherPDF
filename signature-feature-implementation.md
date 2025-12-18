# Signature Feature Enhancement - Implementation Plan

## Current State

**What Works:**
- Signature creation dialog with InkCanvas (320x640)
- Basic signature placement on click
- Signatures are drawn to PDF on save
- Signatures persist in saved PDF (as flattened images)

**What Doesn't Work:**
- Signature dialog is too small
- No visual preview while placing signature
- Cannot resize signature after placement
- Signature doesn't follow mouse cursor before placement

---

## Requirements

### 1. Larger Signature Dialog
**Status:** ✅ COMPLETED
- Increased from 320x640 to 500x900
- Made resizable (min 400x600)

### 2. Mouse Cursor Following
**Status:** ⏳ TO IMPLEMENT
- When "Place Signature" is clicked, signature image should follow mouse cursor
- Semi-transparent preview overlay
- Shows actual size based on SignatureSizeSlider value
- Cursor changes to crosshair

### 3. Click to Place
**Status:** ⏳ TO IMPLEMENT  
- Single click places signature at cursor position
- Signature becomes "selected" with resize handles
- Can drag to reposition before finalizing

### 4. Resizable After Placement
**Status:** ⏳ TO IMPLEMENT
- Corner handles for proportional resize
- Edge handles for width/height resize
- Visual feedback during resize
- Min/max size constraints

### 5. Signature Persistence
**Status:** ✅ WORKS (with limitation)
- Signatures are drawn to PDF as images on save
- **Note:** Once saved, signatures become part of PDF content and cannot be re-edited
- This is correct behavior for legal signatures

---

## Implementation Plan

### Phase 1: Mouse Cursor Preview (2-3 hours)

**Files to Modify:**
- `MainWindow.xaml.cs`
- `PdfPageControl.xaml.cs`
- `PdfPageControl.xaml`

**Steps:**

1. **Add Preview Overlay to MainWindow**
   ```csharp
   private Image? _signaturePreviewImage;
   private bool _isSignaturePlacementActive;
   ```

2. **Create Preview Image on StartSignaturePlacement()**
   - Convert signature template to WPF Image
   - Set opacity to 0.6 for semi-transparent preview
   - Add to window's adorner layer or overlay canvas

3. **Handle Mouse Move Events**
   - Subscribe to `MouseMove` on DocumentScroll or PagesHost
   - Update preview image position to follow cursor
   - Account for scroll position and zoom level

4. **Update Cursor**
   - Change to `Cursors.Cross` when placement active
   - Restore to `Cursors.Arrow` when cancelled/completed

**Code Structure:**
```csharp
private void StartSignaturePlacement()
{
    _isSignaturePlacementActive = true;
    CreateSignaturePreview();
    Mouse.OverrideCursor = Cursors.Cross;
    UpdateStatus("Click to place signature, Esc to cancel");
}

private void CreateSignaturePreview()
{
    // Convert signature template to Image
    // Set size based on SignatureSizeSlider
    // Set opacity to 0.6
    // Add to adorner layer
}

private void HandleMouseMove(object sender, MouseEventArgs e)
{
    if (!_isSignaturePlacementActive || _signaturePreviewImage == null)
        return;
    
    var position = e.GetPosition(PagesHost);
    // Update preview image position
}
```

---

### Phase 2: Resizable Signatures (3-4 hours)

**Files to Modify:**
- `SignaturePlacementViewModel.cs`
- `PdfPageControl.xaml`
- New file: `ResizableSignatureControl.xaml` (custom control)

**Steps:**

1. **Add Selection State to SignaturePlacementViewModel**
   ```csharp
   public bool IsSelected { get; set; }
   public bool IsResizing { get; set; }
   ```

2. **Create ResizableSignatureControl**
   - Custom UserControl with signature image
   - 8 resize handles (4 corners + 4 edges)
   - Drag handle for repositioning
   - Only visible when `IsSelected = true`

3. **Handle Resize Logic**
   - Corner handles: proportional resize
   - Edge handles: width or height only
   - Maintain aspect ratio option
   - Min size: 50x50 points
   - Max size: page dimensions

4. **Update DataTemplate in PdfPageControl.xaml**
   ```xaml
   <DataTemplate DataType="{x:Type models:SignaturePlacementViewModel}">
       <local:ResizableSignatureControl 
           Signature="{Binding}"
           IsSelected="{Binding IsSelected}"
           Width="{Binding CanvasWidth}"
           Height="{Binding CanvasHeight}"/>
   </DataTemplate>
   ```

**Resize Handle Layout:**
```
┌─────┬─────┬─────┐
│ NW  │  N  │ NE  │
├─────┼─────┼─────┤
│  W  │     │  E  │
├─────┼─────┼─────┤
│ SW  │  S  │ SE  │
└─────┴─────┴─────┘
```

---

### Phase 3: Enhanced Placement Flow (1-2 hours)

**Current Flow:**
1. Click "Place Signature"
2. Click on page → signature placed immediately

**New Flow:**
1. Click "Place Signature"
2. Signature follows cursor (semi-transparent)
3. Click on page → signature placed and selected
4. Resize handles appear
5. Can drag to reposition or resize
6. Click outside signature → deselect and finalize
7. Can place multiple signatures

**Implementation:**
```csharp
private void HandlePageClicked(object? sender, PageClickEventArgs e)
{
    if (_isSignaturePlacementActive && _signatureTemplate != null)
    {
        // Place signature
        var placement = CreateSignaturePlacement(e);
        placement.IsSelected = true; // Auto-select after placement
        e.Page.Signatures.Add(placement);
        
        // Don't exit placement mode - allow multiple placements
        // User must press Esc or click "Place Signature" again to exit
    }
    else
    {
        // Deselect all signatures
        DeselectAllSignatures();
    }
}
```

---

### Phase 4: UI/UX Polish (1 hour)

**Enhancements:**

1. **Visual Feedback**
   - Highlight selected signature with blue border
   - Show size dimensions while resizing (e.g., "150 x 75 pt")
   - Snap to grid option (optional)

2. **Keyboard Shortcuts**
   - `Esc`: Cancel placement or deselect
   - `Delete`: Remove selected signature
   - `Ctrl+Z`: Undo last signature placement

3. **Status Bar Updates**
   - "Signature mode: Click to place, Esc to exit"
   - "Signature placed. Drag to move, resize handles to scale"
   - "Signature selected. Press Delete to remove"

4. **Signature Size Slider**
   - Show percentage or point size
   - Preview updates in real-time as slider moves

---

## Technical Considerations

### Coordinate System Conversions

**Canvas → PDF Coordinates:**
```csharp
// Account for:
// - Page rotation
// - Zoom level
// - PDF coordinate system (bottom-left origin)
// - Canvas coordinate system (top-left origin)

var pdfX = canvasX / scaleX;
var pdfY = pageHeight - (canvasY / scaleY);
```

### Performance

**Optimization Strategies:**
- Use `Thumb` control for resize handles (built-in drag support)
- Debounce mouse move events (update every 16ms max)
- Cache signature image bitmap
- Use `RenderTransform` instead of changing Width/Height during drag

### Edge Cases

1. **Signature extends beyond page bounds**
   - Clamp position to keep within page
   - Show warning if signature is too large

2. **Multiple signatures overlap**
   - Z-order based on placement order
   - Click selects topmost signature

3. **Zoom changes while placing**
   - Update preview size to match new zoom
   - Maintain PDF point size

4. **Page rotation**
   - Transform signature bounds correctly
   - Rotate resize handles to match page orientation

---

## Testing Checklist

### Mouse Cursor Following
- [ ] Preview appears when "Place Signature" clicked
- [ ] Preview follows mouse smoothly
- [ ] Preview size matches slider value
- [ ] Preview disappears on Esc
- [ ] Cursor changes to crosshair

### Placement
- [ ] Click places signature at cursor position
- [ ] Signature auto-selects after placement
- [ ] Can place multiple signatures
- [ ] Signatures don't overlap incorrectly

### Resizing
- [ ] Corner handles resize proportionally
- [ ] Edge handles resize width/height only
- [ ] Min/max size constraints work
- [ ] Resize handles visible only when selected
- [ ] Visual feedback during resize

### Persistence
- [ ] Signatures save to PDF correctly
- [ ] Saved signatures appear in correct position
- [ ] Saved signatures have correct size
- [ ] Multiple signatures all save

### Edge Cases
- [ ] Works with rotated pages
- [ ] Works at different zoom levels
- [ ] Works after scrolling
- [ ] Handles page boundaries correctly
- [ ] Delete key removes selected signature

---

## Alternative Approaches

### Option 1: Use Adorner Layer (Recommended)
**Pros:**
- Overlay sits above all content
- Easy to position absolutely
- Built-in WPF support

**Cons:**
- More complex coordinate calculations
- Need to handle adorner lifecycle

### Option 2: Canvas Overlay per Page
**Pros:**
- Simpler coordinate system
- Already have canvas per page

**Cons:**
- Preview only shows on one page at a time
- Need to track which page mouse is over

### Option 3: Window-Level Overlay
**Pros:**
- Simplest implementation
- Preview visible across all pages

**Cons:**
- Coordinate calculations more complex
- Need to handle scroll position

**Recommendation:** Use Option 2 (Canvas Overlay per Page) for simplicity

---

## Estimated Timeline

| Phase | Task | Time | Priority |
|-------|------|------|----------|
| 1 | Mouse cursor preview | 2-3 hours | High |
| 2 | Resizable signatures | 3-4 hours | High |
| 3 | Enhanced placement flow | 1-2 hours | Medium |
| 4 | UI/UX polish | 1 hour | Low |
| **Total** | | **7-10 hours** | |

---

## Future Enhancements (Post-MVP)

1. **Signature Library**
   - Save multiple signatures
   - Quick select from dropdown
   - Default signature setting

2. **Signature Metadata**
   - Add timestamp
   - Add signer name
   - Digital signature support (PKI)

3. **Advanced Editing**
   - Rotate signature
   - Flip horizontal/vertical
   - Adjust transparency

4. **Templates**
   - Pre-defined signature positions
   - "Sign here" markers
   - Auto-place on all pages

---

## Notes

- Signatures are intentionally flattened on save (cannot be re-edited)
- This is standard behavior for PDF signatures
- For editable signatures, would need to store metadata in PDF annotations
- Current implementation is suitable for most use cases

---

**Document Version:** 1.0  
**Last Updated:** 2025-11-20  
**Status:** Ready for Implementation
