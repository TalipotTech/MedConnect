import 'package:excel/excel.dart' as xl;

import '../../data/models/prescription_models.dart';
import 'file_saver.dart';

const _xlsxMime =
    'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';

/// Builds an .xlsx of the given prescriptions (in the order given) and saves/shares it.
/// Times are written in the device's local time, the same as the list shows them.
Future<String> exportPrescriptionsToExcel(
  List<ProviderPrescriptionListItem> items,
) async {
  final excel = xl.Excel.createExcel();
  const sheetName = 'Prescriptions';
  final defaultSheet = excel.getDefaultSheet();
  if (defaultSheet != null && defaultSheet != sheetName) {
    excel.rename(defaultSheet, sheetName);
  }
  final sheet = excel[sheetName];

  const headers = [
    'Scanned',
    'Patient',
    'Phone',
    'Doctor',
    'Clinic',
    'Prescription date',
    'Medicines',
    'Status',
  ];
  sheet.appendRow(headers.map((h) => xl.TextCellValue(h)).toList());
  final headerStyle = xl.CellStyle(
    bold: true,
    backgroundColorHex: xl.ExcelColor.fromHexString('#E8F5E9'),
  );
  for (var c = 0; c < headers.length; c++) {
    sheet
        .cell(xl.CellIndex.indexByColumnRow(columnIndex: c, rowIndex: 0))
        .cellStyle = headerStyle;
  }

  xl.CellValue? text(String? v) {
    final t = v?.trim() ?? '';
    return (t.isEmpty || t.toLowerCase() == 'unknown') ? null : xl.TextCellValue(t);
  }

  // Indian day-first dates, so the sheet reads the same on any phone or PC locale.
  final scannedStyle = xl.CellStyle(
    numberFormat: const xl.CustomDateTimeNumFormat(formatCode: 'dd/mm/yyyy hh:mm'),
  );
  final dateStyle = xl.CellStyle(
    numberFormat: const xl.CustomDateTimeNumFormat(formatCode: 'dd/mm/yyyy'),
  );

  var rowIndex = 0;
  for (final p in items) {
    rowIndex++;
    final scanned = p.receivedAt.toLocal();
    final rxDate = p.prescriptionDate?.toLocal();
    sheet.appendRow([
      xl.DateTimeCellValue.fromDateTime(scanned),
      text(p.patientName),
      text(p.patientPhone),
      text(p.doctorName),
      text(p.clinicName),
      rxDate == null
          ? null
          : xl.DateCellValue(year: rxDate.year, month: rxDate.month, day: rxDate.day),
      xl.IntCellValue(p.medicineCount),
      xl.TextCellValue(p.status.toLowerCase() == 'saved' ? 'Saved' : 'Not saved'),
    ]);
    sheet
        .cell(xl.CellIndex.indexByColumnRow(columnIndex: 0, rowIndex: rowIndex))
        .cellStyle = scannedStyle;
    if (rxDate != null) {
      sheet
          .cell(xl.CellIndex.indexByColumnRow(columnIndex: 5, rowIndex: rowIndex))
          .cellStyle = dateStyle;
    }
  }

  const widths = [18.0, 24.0, 15.0, 22.0, 24.0, 16.0, 11.0, 11.0];
  for (var c = 0; c < widths.length; c++) {
    sheet.setColumnWidth(c, widths[c]);
  }

  final bytes = excel.encode();
  if (bytes == null) {
    throw Exception('Could not create the Excel file');
  }

  final now = DateTime.now();
  String two(int n) => n.toString().padLeft(2, '0');
  final fileName =
      'prescriptions_${now.year}-${two(now.month)}-${two(now.day)}_${two(now.hour)}${two(now.minute)}.xlsx';
  await saveFile(bytes, fileName, _xlsxMime);
  return fileName;
}
