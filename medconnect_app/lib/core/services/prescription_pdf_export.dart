import 'package:pdf/pdf.dart';
import 'package:pdf/widgets.dart' as pw;

import '../../data/models/prescription_models.dart';
import 'file_saver.dart';

/// Builds an A4 landscape PDF table of the given prescriptions (in the order given)
/// and saves/shares it. [filterSummary] describes what the list was filtered to, so
/// the printout says what it contains. Times are in the device's local time.
Future<String> exportPrescriptionsToPdf(
  List<ProviderPrescriptionListItem> items, {
  required String filterSummary,
}) async {
  final now = DateTime.now();
  String two(int n) => n.toString().padLeft(2, '0');
  String day(DateTime d) => '${two(d.day)}/${two(d.month)}/${d.year}';
  String dayTime(DateTime d) => '${day(d)} ${two(d.hour)}:${two(d.minute)}';

  // The built-in PDF font (Helvetica) covers Latin-1 only; anything else (for example
  // a stray OCR character) would stop the export, so it is swapped for a safe stand-in.
  String safe(String? v) {
    final t = (v ?? '').trim();
    if (t.isEmpty || t.toLowerCase() == 'unknown') return '-';
    return t
        .replaceAll(RegExp('[\u2018\u2019]'), "'")
        .replaceAll(RegExp('[\u201C\u201D]'), '"')
        .replaceAll(RegExp('[\u2013\u2014]'), '-')
        .replaceAll(RegExp(r'[^\x00-\xFF]'), '?');
  }

  final headers = [
    '#',
    'Scanned',
    'Patient',
    'Phone',
    'Doctor',
    'Clinic',
    'Rx date',
    'Meds',
    'Status',
  ];
  final rows = <List<String>>[];
  for (var i = 0; i < items.length; i++) {
    final p = items[i];
    final rxDate = p.prescriptionDate?.toLocal();
    rows.add([
      '${i + 1}',
      dayTime(p.receivedAt.toLocal()),
      safe(p.patientName),
      safe(p.patientPhone),
      safe(p.doctorName),
      safe(p.clinicName),
      rxDate == null ? '-' : day(rxDate),
      '${p.medicineCount}',
      p.status.toLowerCase() == 'saved' ? 'Saved' : 'Not saved',
    ]);
  }

  const green = PdfColor.fromInt(0xFF2E7D32);
  final doc = pw.Document(title: 'Prescriptions', creator: 'Suham.AI');
  doc.addPage(
    pw.MultiPage(
      pageFormat: PdfPageFormat.a4.landscape,
      margin: const pw.EdgeInsets.all(28),
      header: (context) => pw.Column(
        crossAxisAlignment: pw.CrossAxisAlignment.start,
        children: [
          pw.Row(
            mainAxisAlignment: pw.MainAxisAlignment.spaceBetween,
            children: [
              pw.Text(
                'Prescriptions',
                style: pw.TextStyle(fontSize: 18, fontWeight: pw.FontWeight.bold, color: green),
              ),
              pw.Text('Suham.AI', style: const pw.TextStyle(fontSize: 10, color: PdfColors.grey700)),
            ],
          ),
          pw.SizedBox(height: 4),
          pw.Text(
            '${safe(filterSummary)}  |  ${items.length} prescriptions  |  Exported ${dayTime(now)}',
            style: const pw.TextStyle(fontSize: 9, color: PdfColors.grey700),
          ),
          pw.SizedBox(height: 10),
        ],
      ),
      footer: (context) => pw.Align(
        alignment: pw.Alignment.centerRight,
        child: pw.Text(
          'Page ${context.pageNumber} of ${context.pagesCount}',
          style: const pw.TextStyle(fontSize: 8, color: PdfColors.grey600),
        ),
      ),
      build: (context) => [
        pw.TableHelper.fromTextArray(
          headers: headers,
          data: rows,
          headerStyle: pw.TextStyle(fontSize: 9, fontWeight: pw.FontWeight.bold),
          headerDecoration: const pw.BoxDecoration(color: PdfColor.fromInt(0xFFE8F5E9)),
          cellStyle: const pw.TextStyle(fontSize: 9),
          oddRowDecoration: const pw.BoxDecoration(color: PdfColor.fromInt(0xFFF7F7F7)),
          border: const pw.TableBorder(
            horizontalInside: pw.BorderSide(color: PdfColors.grey300, width: 0.5),
            bottom: pw.BorderSide(color: PdfColors.grey400, width: 0.5),
          ),
          cellPadding: const pw.EdgeInsets.symmetric(horizontal: 4, vertical: 4),
          headerAlignment: pw.Alignment.centerLeft,
          cellAlignment: pw.Alignment.centerLeft,
          cellAlignments: {0: pw.Alignment.centerRight, 7: pw.Alignment.centerRight},
          columnWidths: const {
            0: pw.FixedColumnWidth(22),
            1: pw.FixedColumnWidth(78),
            2: pw.FlexColumnWidth(2.2),
            3: pw.FixedColumnWidth(70),
            4: pw.FlexColumnWidth(2),
            5: pw.FlexColumnWidth(2.2),
            6: pw.FixedColumnWidth(56),
            7: pw.FixedColumnWidth(34),
            8: pw.FixedColumnWidth(50),
          },
        ),
      ],
    ),
  );

  final bytes = await doc.save();
  final fileName =
      'prescriptions_${now.year}-${two(now.month)}-${two(now.day)}_${two(now.hour)}${two(now.minute)}.pdf';
  await saveFile(bytes, fileName, 'application/pdf');
  return fileName;
}
