import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

/// Results of refining a prescription (whole image or a selected area), newest first.
/// A refine never replaces the original reading; its results are kept in the prescription's
/// refinement history, which this card shows. The newest result starts open.
class RefinementResultsCard extends StatelessWidget {
  final List<dynamic> history;

  const RefinementResultsCard({super.key, required this.history});

  @override
  Widget build(BuildContext context) {
    final entries = history.whereType<Map>().toList().reversed.toList();
    if (entries.isEmpty) return const SizedBox.shrink();

    return Card(
      margin: const EdgeInsets.fromLTRB(16, 0, 16, 16),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Icon(Icons.auto_fix_high, color: Colors.purple, size: 20),
                const SizedBox(width: 8),
                Text(
                  'Refined results (${entries.length})',
                  style: const TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                ),
              ],
            ),
            const SizedBox(height: 4),
            Text(
              'What advanced scanning read when you refined this prescription. The original reading below is unchanged.',
              style: TextStyle(fontSize: 12, color: Colors.grey[700]),
            ),
            const SizedBox(height: 8),
            for (var i = 0; i < entries.length; i++) _RefinementTile(entry: entries[i], initiallyExpanded: i == 0),
          ],
        ),
      ),
    );
  }
}

class _RefinementTile extends StatelessWidget {
  final Map entry;
  final bool initiallyExpanded;

  const _RefinementTile({required this.entry, required this.initiallyExpanded});

  @override
  Widget build(BuildContext context) {
    final isArea = entry['refinementType'] == 'selection';
    final when = DateTime.tryParse(entry['timestamp']?.toString() ?? '')?.toLocal();
    final medicines = (entry['extractedMedicines'] as List?)?.whereType<Map>().toList() ?? const [];

    return Card(
      margin: const EdgeInsets.only(top: 8),
      color: isArea ? Colors.green[50] : Colors.purple[50],
      child: ExpansionTile(
        initiallyExpanded: initiallyExpanded,
        leading: Icon(isArea ? Icons.crop : Icons.refresh, color: isArea ? Colors.green[700] : Colors.purple),
        title: Text(isArea ? 'Selected area' : 'Whole prescription',
            style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text([
          if (when != null) DateFormat('d MMM yyyy, HH:mm').format(when),
          '${medicines.length} medicine${medicines.length == 1 ? '' : 's'}',
        ].join('  ·  ')),
        childrenPadding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
        expandedCrossAxisAlignment: CrossAxisAlignment.start,
        children: medicines.isEmpty
            ? [const Text('No medicines were read in this area.')]
            : [
                for (final m in medicines)
                  Padding(
                    padding: const EdgeInsets.symmetric(vertical: 4),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Padding(
                          padding: EdgeInsets.only(top: 2),
                          child: Icon(Icons.medication, size: 18, color: Colors.grey),
                        ),
                        const SizedBox(width: 8),
                        Expanded(child: RefinedMedicineLine(medicine: m)),
                      ],
                    ),
                  ),
              ],
      ),
    );
  }
}

/// One medicine read by a refine: brand (or drug) name, the drug under it when both are
/// given, then dose and frequency. Empty fields are left out rather than shown blank.
class RefinedMedicineLine extends StatelessWidget {
  final Map medicine;

  const RefinedMedicineLine({super.key, required this.medicine});

  String? _text(String key) {
    final v = medicine[key]?.toString().trim();
    return (v == null || v.isEmpty) ? null : v;
  }

  @override
  Widget build(BuildContext context) {
    final brand = _text('brandName');
    final drug = _text('drugName');
    final detail = [_text('dosage'), _text('frequency')].whereType<String>().join(' · ');
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(brand ?? drug ?? 'Unnamed medicine', style: const TextStyle(fontWeight: FontWeight.w500)),
        if (brand != null && drug != null && drug != brand)
          Text(drug, style: TextStyle(fontSize: 12, color: Colors.grey[700], fontStyle: FontStyle.italic)),
        if (detail.isNotEmpty) Text(detail, style: TextStyle(fontSize: 12, color: Colors.grey[800])),
      ],
    );
  }
}
