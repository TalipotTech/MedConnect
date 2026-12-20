import 'package:flutter/material.dart';
import 'scan_quality.dart';

/// Side-by-side comparison of two reads of the same consultation document (the original scan and
/// an advanced rescan, say). Fields that differ are highlighted (amber, with a ≠ marker); inside a
/// differing text, the words the other read doesn't have are marked; list items read by only one
/// side are flagged. Works on both shapes the API returns: the stored record (vital_signs,
/// diagnosis {primary, secondary}) and a rescan (vitals, diagnosis [..]).
class ExtractionCompareView extends StatefulWidget {
  final Map<String, dynamic> left;
  final Map<String, dynamic> right;
  final String leftTitle;
  final String rightTitle;
  final String? leftSubtitle;
  final String? rightSubtitle;

  const ExtractionCompareView({
    super.key,
    required this.left,
    required this.right,
    this.leftTitle = 'Original scan',
    this.rightTitle = 'Advanced rescan',
    this.leftSubtitle,
    this.rightSubtitle,
  });

  @override
  State<ExtractionCompareView> createState() => _ExtractionCompareViewState();
}

class _ExtractionCompareViewState extends State<ExtractionCompareView> {
  bool _onlyDifferences = false;

  static final Color _diffColor = Colors.amber.shade100;
  static final Color _diffBorder = Colors.amber.shade700;

  @override
  Widget build(BuildContext context) {
    final a = _Read.from(widget.left);
    final b = _Read.from(widget.right);
    final sections = _sections(a, b);
    final diffCount = sections.fold<int>(0, (sum, s) => sum + s.diffCount);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            _headerCard(widget.leftTitle, widget.leftSubtitle),
            const SizedBox(width: 8),
            _headerCard(widget.rightTitle, widget.rightSubtitle),
          ],
        ),
        const SizedBox(height: 8),
        _summary(diffCount),
        SwitchListTile(
          contentPadding: EdgeInsets.zero,
          dense: true,
          title: const Text('Only show differences'),
          value: _onlyDifferences,
          onChanged: (v) => setState(() => _onlyDifferences = v),
        ),
        for (final s in sections)
          if (s.hasContent && (!_onlyDifferences || s.diffCount > 0)) _section(s),
      ],
    );
  }

  List<_Section> _sections(_Read a, _Read b) => [
        _Section('Patient on document', Icons.person, [
          _Row('Name', a.patientName, b.patientName),
          _Row('Age', a.patientAge, b.patientAge),
          _Row('Sex', a.patientGender, b.patientGender),
        ]),
        _Section('Document', Icons.local_hospital, [
          _Row('Title', a.docTitle, b.docTitle),
          _Row('Facility', a.facility, b.facility),
          _Row('Patient ID there', a.facilityPatientId, b.facilityPatientId),
          _Row('Date', a.docDate, b.docDate),
          _Row('Referred by', a.referringDoctor, b.referringDoctor),
          _Row('Reported by', a.reportingDoctor, b.reportingDoctor),
        ]),
        _Section('Chief complaint', Icons.report_problem, [_Row('', a.chiefComplaint, b.chiefComplaint)]),
        _Section.list('Symptoms', Icons.sick, a.symptoms, b.symptoms),
        _Section('Vital signs', Icons.favorite, [
          for (final key in _Read.vitalLabels.keys)
            _Row(_Read.vitalLabels[key]!, a.vitals[key], b.vitals[key], numeric: true),
        ]),
        _Section('Examination', Icons.accessibility_new, [_Row('', a.examination, b.examination)]),
        _Section.list('Diagnosis', Icons.medical_services, a.diagnoses, b.diagnoses),
        _Section('Clinical notes / findings', Icons.notes, [_Row('', a.notes, b.notes)]),
        _Section('Follow up', Icons.event, [_Row('', a.followUp, b.followUp)]),
      ];

  Widget _headerCard(String title, String? subtitle) => Expanded(
        child: Container(
          padding: const EdgeInsets.all(8),
          decoration: BoxDecoration(
            color: Colors.grey.shade100,
            borderRadius: BorderRadius.circular(8),
            border: Border.all(color: Colors.grey.shade300),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(title, style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13)),
              if (subtitle != null && subtitle.isNotEmpty)
                Text(subtitle, style: TextStyle(fontSize: 11, color: Colors.grey[700])),
            ],
          ),
        ),
      );

  Widget _summary(int diffCount) {
    final same = diffCount == 0;
    return Container(
      padding: const EdgeInsets.all(10),
      decoration: BoxDecoration(
        color: same ? Colors.green.shade50 : _diffColor,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: same ? Colors.green.shade300 : _diffBorder),
      ),
      child: Row(
        children: [
          Icon(same ? Icons.check_circle : Icons.difference,
              color: same ? Colors.green.shade700 : Colors.amber.shade900),
          const SizedBox(width: 8),
          Expanded(
            child: Text(
              same
                  ? 'Both reads found the same details.'
                  : '$diffCount difference${diffCount == 1 ? '' : 's'} found. Changed words are marked below.',
              style: const TextStyle(fontWeight: FontWeight.w600),
            ),
          ),
        ],
      ),
    );
  }

  Widget _section(_Section s) {
    return Container(
      margin: const EdgeInsets.only(top: 10),
      padding: const EdgeInsets.all(10),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: s.diffCount > 0 ? _diffBorder : Colors.grey.shade300),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              Icon(s.icon, size: 18, color: Theme.of(context).primaryColor),
              const SizedBox(width: 6),
              Expanded(child: Text(s.title, style: const TextStyle(fontWeight: FontWeight.bold))),
              if (s.diffCount > 0)
                ScanInfoChip('${s.diffCount} differ', icon: Icons.difference, color: Colors.amber),
            ],
          ),
          const SizedBox(height: 6),
          if (s.listA != null)
            _listComparison(s.listA!, s.listB!)
          else
            for (final row in s.rows)
              if (row.hasContent && (!_onlyDifferences || !row.isSame)) _row(row),
        ],
      ),
    );
  }

  Widget _row(_Row row) {
    final differs = !row.isSame;
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (row.label.isNotEmpty || differs)
            Row(
              children: [
                if (row.label.isNotEmpty)
                  Text(row.label, style: TextStyle(fontSize: 12, color: Colors.grey[700])),
                if (differs) ...[
                  if (row.label.isNotEmpty) const SizedBox(width: 6),
                  Text('≠ differs',
                      style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: Colors.amber.shade900)),
                ],
              ],
            ),
          const SizedBox(height: 2),
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(child: _valueBox(row.a, other: row.b, highlight: differs, numeric: row.numeric)),
              const SizedBox(width: 8),
              Expanded(child: _valueBox(row.b, other: row.a, highlight: differs, numeric: row.numeric)),
            ],
          ),
        ],
      ),
    );
  }

  /// A value; when the two sides differ, the words the other side doesn't have are marked.
  Widget _valueBox(String? text, {String? other, required bool highlight, bool numeric = false, String? marker}) {
    final shown = (text == null || text.trim().isEmpty) ? '—' : text.trim();
    Widget content;
    if (highlight && !numeric && shown != '—' && other != null && other.trim().isNotEmpty) {
      final otherWords = _words(other).toSet();
      content = Text.rich(TextSpan(
        style: const TextStyle(fontSize: 13, color: Colors.black87),
        children: [
          for (final token in RegExp(r'\S+|\s+').allMatches(shown).map((m) => m.group(0)!))
            if (token.trim().isEmpty || _words(token).every(otherWords.contains))
              TextSpan(text: token)
            else
              TextSpan(
                text: token,
                style: TextStyle(
                  backgroundColor: Colors.amber.shade300,
                  fontWeight: FontWeight.w600,
                ),
              ),
        ],
      ));
    } else {
      content = Text(shown, style: const TextStyle(fontSize: 13));
    }
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 6),
      decoration: BoxDecoration(
        color: highlight ? _diffColor : Colors.grey.shade100,
        borderRadius: BorderRadius.circular(6),
        border: Border.all(color: highlight ? _diffBorder : Colors.grey.shade300),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          content,
          if (marker != null)
            Text(marker, style: TextStyle(fontSize: 10, fontWeight: FontWeight.bold, color: Colors.amber.shade900)),
        ],
      ),
    );
  }

  Widget _listComparison(List<String> a, List<String> b) {
    final normA = a.map(_norm).toSet(), normB = b.map(_norm).toSet();
    Widget column(List<String> items, Set<String> other) {
      final visible = items.where((i) => !_onlyDifferences || !other.contains(_norm(i))).toList();
      if (visible.isEmpty) {
        return _valueBox(items.isEmpty ? 'None read' : 'Same as the other read', highlight: false);
      }
      return Column(
        children: [
          for (final item in visible)
            Padding(
              padding: const EdgeInsets.only(bottom: 4),
              child: _valueBox(item,
                  highlight: !other.contains(_norm(item)),
                  numeric: true, // whole item is the difference; no word marking
                  marker: other.contains(_norm(item)) ? null : 'Only in this read'),
            ),
        ],
      );
    }

    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Expanded(child: column(a, normB)),
        const SizedBox(width: 8),
        Expanded(child: column(b, normA)),
      ],
    );
  }
}

/// Case, spacing and punctuation are not differences.
String _norm(String? value) => (value ?? '')
    .toLowerCase()
    .replaceAll(RegExp(r'[^a-z0-9/+\-]+'), ' ')
    .trim()
    .replaceAll(RegExp(r'\s+'), ' ');

/// Words for marking changes: letters and digits only, so "urine/" matches "urine" and a lone "-"
/// is never marked.
Iterable<String> _words(String text) =>
    text.toLowerCase().split(RegExp(r'[^a-z0-9]+')).where((w) => w.isNotEmpty);

/// Vitals compare by their numbers only: "120/80 mmHg" == "120/80", "130.0 bpm" == "130".
String _numbers(String? value) => RegExp(r'\d+(\.\d+)?')
    .allMatches(value ?? '')
    .map((m) => double.parse(m.group(0)!))
    .map((n) => n == n.roundToDouble() ? n.toInt().toString() : n.toString())
    .join('/');

class _Row {
  final String label;
  final String? a;
  final String? b;
  final bool numeric;

  _Row(this.label, this.a, this.b, {this.numeric = false});

  bool get hasContent => (a?.trim().isNotEmpty ?? false) || (b?.trim().isNotEmpty ?? false);
  bool get isSame => numeric ? _numbers(a) == _numbers(b) && (_numbers(a).isNotEmpty || _norm(a) == _norm(b)) : _norm(a) == _norm(b);
}

class _Section {
  final String title;
  final IconData icon;
  final List<_Row> rows;
  final List<String>? listA;
  final List<String>? listB;

  _Section(this.title, this.icon, this.rows)
      : listA = null,
        listB = null;

  _Section.list(this.title, this.icon, List<String> a, List<String> b)
      : rows = const [],
        listA = a,
        listB = b;

  bool get hasContent => listA != null ? (listA!.isNotEmpty || listB!.isNotEmpty) : rows.any((r) => r.hasContent);

  int get diffCount {
    if (listA != null) {
      final na = listA!.map(_norm).toSet(), nb = listB!.map(_norm).toSet();
      return na.difference(nb).length + nb.difference(na).length;
    }
    return rows.where((r) => r.hasContent && !r.isSame).length;
  }
}

/// One read of the document, flattened from either response shape.
class _Read {
  static const vitalLabels = {
    'blood_pressure': 'BP',
    'pulse': 'Pulse',
    'temperature': 'Temperature',
    'spo2': 'SpO2',
    'weight': 'Weight',
    'height': 'Height',
  };

  String? patientName, patientAge, patientGender;
  String? docTitle, facility, facilityPatientId, docDate, referringDoctor, reportingDoctor;
  String? chiefComplaint, examination, notes, followUp;
  List<String> symptoms = [];
  List<String> diagnoses = [];
  Map<String, String> vitals = {};

  static _Read from(Map<String, dynamic> d) {
    final r = _Read();
    final info = d['patient_info'] is Map ? d['patient_info'] as Map : const {};
    final doc = d['source_document'] is Map ? d['source_document'] as Map : const {};
    r.patientName = _text(info['name']);
    r.patientAge = _text(info['age']);
    r.patientGender = _text(info['gender']);
    r.docTitle = _text(doc['document_title']);
    r.facility = _text(doc['facility_name']);
    r.facilityPatientId = _text(doc['facility_patient_id']);
    r.docDate = _text(doc['document_date']) ?? _text(info['date_of_visit']);
    r.referringDoctor = _text(doc['referring_doctor']);
    r.reportingDoctor = _text(doc['reporting_doctor']);
    r.chiefComplaint = _text(d['chief_complaint']);
    r.examination = _text(d['physical_examination']);
    // The stored record keeps the notes twice (clinical_notes and history_of_present_illness).
    r.notes = _text(d['clinical_notes']) ?? _text(d['history_of_present_illness']);
    r.followUp = _text(d['follow_up']);
    if (d['symptoms'] is List) {
      r.symptoms = (d['symptoms'] as List).map(_text).whereType<String>().toList();
    }
    final diagnosis = d['diagnosis'];
    if (diagnosis is List) {
      r.diagnoses = diagnosis.map(_text).whereType<String>().toList();
    } else if (diagnosis is Map) {
      r.diagnoses = [
        _text(diagnosis['primary']),
        if (diagnosis['secondary'] is List) ...(diagnosis['secondary'] as List).map(_text),
        if (diagnosis['differential'] is List) ...(diagnosis['differential'] as List).map(_text),
      ].whereType<String>().toList();
    }
    final v = d['vital_signs'] is Map ? d['vital_signs'] as Map : (d['vitals'] is Map ? d['vitals'] as Map : const {});
    for (final key in vitalLabels.keys) {
      final t = _text(v[key]);
      if (t != null) r.vitals[key] = t;
    }
    return r;
  }

  /// Plain text for a string or a small object ({value, unit}, {systolic, diastolic},
  /// {name, duration, severity}); null when empty.
  static String? _text(dynamic v) {
    String plain(dynamic x) {
      if (x == null) return '';
      if (x is List) return x.map(plain).where((t) => t.isNotEmpty).join(', ');
      if (x is Map) {
        String part(String key) {
          final p = x[key];
          return (p == null || '$p'.trim().isEmpty || '$p' == 'null') ? '' : '$p'.trim();
        }
        if (part('systolic').isNotEmpty || part('diastolic').isNotEmpty) {
          final unit = part('unit');
          return '${part('systolic')}/${part('diastolic')}${unit.isEmpty ? '' : ' $unit'}';
        }
        if (x.containsKey('value')) {
          final value = part('value');
          if (value.isEmpty) return '';
          final unit = part('unit');
          return unit.isEmpty ? value : '$value $unit';
        }
        if (x.containsKey('name')) {
          final name = part('name');
          final extras = [
            if (part('duration').isNotEmpty) 'for ${part('duration')}',
            if (part('severity').isNotEmpty) part('severity'),
          ];
          return extras.isEmpty || name.isEmpty ? name : '$name (${extras.join(', ')})';
        }
        return x.values.map(plain).where((t) => t.isNotEmpty).join(', ');
      }
      final t = x.toString().trim();
      return t == 'null' ? '' : t;
    }

    final t = plain(v);
    return t.isEmpty ? null : t;
  }
}
