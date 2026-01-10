# Prescription Scan Enhancement - Quick User Guide

## 🔍 Feature 1: Zoom & Pan

### How to Use:
1. **Zoom In**: Click the 🔍➕ button in the toolbar
2. **Zoom Out**: Click the 🔍➖ button in the toolbar  
3. **Reset View**: Click the ⬜ (fit screen) button to return to original size
4. **Pan**: After zooming, drag the image to move around
5. **Pinch Zoom**: On mobile/tablet, use two fingers to zoom

### Why Use It:
- Inspect small text or illegible handwriting
- Verify medicine names and dosages
- Check doctor's signature or stamp
- Review date and patient information

---

## ✂️ Feature 2: Select & Refine Region

### How to Use:
1. **Enter Selection Mode**: Click the ✂️ (crop) icon in the toolbar
   - Icon turns green when active
   - Black overlay appears on image
   
2. **Select Region**: 
   - Tap and drag on the area you want to refine
   - A blue rectangle shows your selection
   - Corner handles indicate the selected area
   
3. **Refine with AI**:
   - Click the green "Refine with Gemini Pro" button
   - Wait 15-30 seconds for AI processing
   - See "Refining with Gemini 2.5 Pro..." message
   
4. **View Results**:
   - Prescription automatically reloads with refined data
   - Green success message appears
   - Updated medicines list shows improved OCR results

### When to Use:
- Original OCR missed or misread medicines
- Handwriting is particularly difficult in one area
- Need better accuracy for critical prescriptions
- Want to use premium AI (Gemini Pro) for specific regions

### Tips:
- Select smaller regions for faster processing
- Focus on areas with dense text or poor handwriting
- Use after initial scan shows low confidence
- Can refine multiple regions sequentially

---

## 📜 Feature 3: View Refinement History

### How to Use:
1. **Open History**: Click the 🕐 (history) icon in the toolbar
   - Only appears after at least one refinement
   
2. **Browse Refinements**: 
   - Each card shows refinement number and timestamp
   - Purple-themed cards in chronological order
   
3. **Expand Details**:
   - Click on any refinement card to expand
   - View:
     - AI model used (gemini-2.5-pro or gemini-2.5-flash)
     - Extracted medicines from that refinement
     - Region coordinates
     - Processing notes
     
4. **Compare Versions**:
   - See how OCR improved over time
   - Identify which refinement gave best results
   - Track AI model performance

5. **Close History**: Click the ❌ button in the header

### Why Use It:
- Quality assurance - verify refinement accuracy
- Audit trail for critical prescriptions
- Learning - understand AI model capabilities
- Troubleshooting - see which regions were refined

---

## 🎯 Complete Workflow Example

### Scenario: Difficult Prescription with Illegible Medicine Names

**Step 1: Initial View**
```
✓ Prescription scanned
✓ Initial OCR completed
⚠ Confidence: Low (medicines section unclear)
```

**Step 2: Zoom & Inspect**
```
1. Click Zoom In button 2-3 times
2. Pan to medicines section
3. Identify problematic area (doctor's handwriting)
```

**Step 3: Select & Refine**
```
1. Click crop icon to enter selection mode
2. Drag to select medicines section (3-4 medicine names)
3. Click "Refine with Gemini Pro"
4. Wait 20 seconds for processing
✓ Success! Medicines extracted correctly
```

**Step 4: Verify Results**
```
1. Check updated medicines list
2. Compare with original image (using zoom)
3. Verify brand names, generic names, dosages
✓ All medicines correctly identified
```

**Step 5: Second Refinement (Optional)**
```
Scenario: One medicine still unclear

1. Enter selection mode again
2. Select just that one medicine
3. Refine with Gemini Pro
4. Wait 15 seconds (smaller region = faster)
✓ Success! Final medicine corrected
```

**Step 6: Review History**
```
1. Click history icon
2. See 2 refinements:
   - Refinement 1: 4 medicines extracted
   - Refinement 2: 1 medicine corrected
3. Verify timestamps and models used
✓ Complete audit trail available
```

---

## 🚀 Quick Tips

### Best Practices:
- ✅ **Zoom first** - Visually inspect before refining
- ✅ **Small regions** - Select only problematic areas for faster processing
- ✅ **Use Pro model** - For critical prescriptions requiring highest accuracy
- ✅ **Check history** - Review refinements to ensure quality

### Common Use Cases:
1. **Blurry Photo**: Zoom in to see if text is legible, then refine if needed
2. **Partial OCR**: Original scan got some medicines, refine the rest
3. **Verification**: Use refinement to double-check critical prescriptions
4. **Quality Control**: Pharmacists can refine before dispensing

### Troubleshooting:
- **Selection not showing**: Make sure crop icon is green (active)
- **Refinement fails**: Check internet connection, try again
- **History not appearing**: Need at least one completed refinement
- **Zoom not working**: Click reset button, then try again

---

## 📊 Understanding Refinement Results

### What Gets Improved:
- ✓ Medicine names (brand and generic)
- ✓ Dosage/strength
- ✓ Frequency and timing
- ✓ Duration
- ✓ Special instructions

### What Stays the Same:
- ✗ Original image (unchanged)
- ✗ Patient information (unless refined)
- ✗ Doctor information (unless refined)
- ✗ Previous refinement history (preserved)

### Confidence Indicators:
- 🟢 **High**: >80% confidence, OCR reliable
- 🟡 **Medium**: 60-80% confidence, consider refining
- 🔴 **Low**: <60% confidence, refinement recommended

---

## ⚡ Keyboard Shortcuts (Web)

- **Zoom In**: `Ctrl + Plus`
- **Zoom Out**: `Ctrl + Minus`
- **Reset Zoom**: `Ctrl + 0`
- **Pan**: `Arrow keys` (when zoomed)

---

## 📱 Mobile Gestures

- **Zoom**: Pinch with two fingers
- **Pan**: Drag with one finger (when zoomed)
- **Reset**: Double-tap image
- **Select**: Long press and drag

---

## 💡 Pro Tips

1. **Batch Refinement**: Refine all unclear medicines in one selection
2. **Compare Models**: Try Flash first (faster), Pro if needed (more accurate)
3. **Document Changes**: Use history to track what was refined and when
4. **Quality Assurance**: Always zoom to verify refined results against original

---

## 🎓 Training Points for Staff

### For Doctors:
- Use zoom to verify prescriptions before finalizing
- Refine if your handwriting wasn't recognized correctly
- Check refinement history for quality assurance

### For Pharmacists:
- Zoom to read unclear prescriptions
- Refine before dispensing if confidence is low
- Use history to track changes and verify accuracy
- Document refinements for legal compliance

### For Patients:
- Zoom to see prescription details clearly
- Request refinement if medicines look incorrect
- View history to understand what changed

---

## ⚠️ Important Notes

- **Processing Time**: Refinements take 15-35 seconds
- **Internet Required**: AI processing needs active connection
- **History Limit**: Currently unlimited, may be limited in future
- **Image Quality**: Better source images = better refinement results
- **Cost**: Gemini Pro refinements may incur additional API costs

---

## 🆘 Support

**Issues? Questions?**
- Check history to see what was refined
- Try resetting zoom and re-selecting region
- Contact support with prescription ID for assistance
- Include refinement timestamp for faster troubleshooting

**Feedback Welcome!**
Let us know how these features improve your prescription processing workflow.
