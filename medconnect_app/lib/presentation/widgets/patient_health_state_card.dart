import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../../core/network/api_client.dart';
import '../../core/network/api_error.dart';

/// The AI analysis at the top of a doctor's patient dashboard: the patient's current health state,
/// the actions needed now, and a plain-language message for the patient (to be sent by WhatsApp
/// later). Made by the API from everything already read for the patient; made once on first open
/// and reused until the doctor taps Update.
class PatientHealthStateCard extends StatefulWidget {
  final int patientId;

  const PatientHealthStateCard({super.key, required this.patientId});

  @override
  State<PatientHealthStateCard> createState() => _PatientHealthStateCardState();
}

class _PatientHealthStateCardState extends State<PatientHealthStateCard> {
  final ApiClient _apiClient = ApiClient();
  Map<String, dynamic>? _doc;
  bool _loading = false;
  bool _hidden = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void didUpdateWidget(PatientHealthStateCard oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.patientId != widget.patientId) {
      _doc = null;
      _load();
    }
  }

  Future<void> _load({bool regenerate = false}) async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      Map<String, dynamic>? doc;
      if (!regenerate) {
        final existing = await _apiClient.get('/patients/${widget.patientId}/health-state');
        if (existing.data is Map) doc = Map<String, dynamic>.from(existing.data as Map);
      }
      if (doc == null) {
        final made = await _apiClient.post(
          '/patients/${widget.patientId}/health-state',
          options: Options(receiveTimeout: const Duration(minutes: 3)),
        );
        if (made.data is Map) doc = Map<String, dynamic>.from(made.data as Map);
      }
      if (mounted) {
        setState(() {
          _doc = doc;
          _loading = false;
        });
      }
    } catch (e) {
      final forbidden = e is DioException && e.response?.statusCode == 403;
      if (mounted) {
        setState(() {
          _loading = false;
          // Roles without access simply don't see the card.
          _hidden = forbidden;
          _error = forbidden ? null : friendlyApiError(e, fallback: 'The health state could not be worked out. Try again.');
        });
      }
    }
  }

  static String _clean(dynamic value) {
    final text = value?.toString().trim() ?? '';
    return text == 'null' ? '' : text;
  }

  @override
  Widget build(BuildContext context) {
    if (_hidden) return const SizedBox.shrink();
    final doc = _doc;
    final s = doc?['state'] is Map ? Map<String, dynamic>.from(doc!['state'] as Map) : const <String, dynamic>{};
    List<Map<String, dynamic>> maps(String key) => (s[key] as List? ?? const [])
        .whereType<Map>()
        .map((m) => Map<String, dynamic>.from(m))
        .toList();
    List<String> strings(String key) =>
        (s[key] as List? ?? const []).map(_clean).where((t) => t.isNotEmpty).toList();

    final status = _clean(s['status']).toLowerCase();
    final (statusLabel, statusColor) = switch (status) {
      'urgent' => ('Urgent', Colors.red.shade700),
      'needs_attention' => ('Needs attention', Colors.orange.shade800),
      'stable' => ('Stable', Colors.green.shade700),
      _ => ('', Colors.blueGrey),
    };
    final problems = maps('active_problems').where((p) => _clean(p['name']).isNotEmpty).toList();
    final medicines = strings('current_medicines');
    final actions = maps('immediate_actions').where((a) => _clean(a['action']).isNotEmpty).toList();
    final redFlags = strings('red_flags');
    final followUp = _clean(s['follow_up']);
    final message = _clean(s['patient_message']);
    final sources = (doc?['sources'] as List? ?? const []).whereType<Map>().toList();
    final recordCount = sources.where((x) => x['kind'] != 'prescription').length;
    final prescriptionCount = sources.length - recordCount;
    final createdAt = DateTime.tryParse(_clean(doc?['created_at']))?.toLocal();

    Widget heading(String text, IconData icon, Color color) => Padding(
          padding: const EdgeInsets.only(top: 12, bottom: 4),
          child: Row(
            children: [
              Icon(icon, size: 16, color: color),
              const SizedBox(width: 6),
              Text(text, style: TextStyle(fontSize: 13, fontWeight: FontWeight.bold, color: color)),
            ],
          ),
        );
    Widget bullet(String text, {String? detail}) => Padding(
          padding: const EdgeInsets.only(left: 4, bottom: 4),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('• $text', style: const TextStyle(fontSize: 13)),
              if (detail != null && detail.isNotEmpty)
                Padding(
                  padding: const EdgeInsets.only(left: 10),
                  child: Text(detail, style: TextStyle(fontSize: 12, color: Colors.grey[700])),
                ),
            ],
          ),
        );
    Color priorityColor(String p) => switch (p.toLowerCase()) {
          'urgent' => Colors.red.shade700,
          'high' => Colors.orange.shade800,
          _ => Colors.blueGrey.shade600,
        };

    return Card(
      margin: const EdgeInsets.only(top: 8),
      color: Colors.indigo.shade50,
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Icon(Icons.monitor_heart, color: Colors.indigo),
                const SizedBox(width: 8),
                const Expanded(
                  child: Text('Current health state',
                      style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: Colors.indigo)),
                ),
                if (!_loading && doc != null)
                  TextButton.icon(
                    onPressed: () => _load(regenerate: true),
                    icon: const Icon(Icons.refresh, size: 18),
                    label: const Text('Update'),
                  ),
              ],
            ),
            if (_loading)
              const Padding(
                padding: EdgeInsets.symmetric(vertical: 12),
                child: Row(
                  children: [
                    SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2)),
                    SizedBox(width: 12),
                    Expanded(child: Text('Reviewing all of this patient\'s records…')),
                  ],
                ),
              )
            else if (_error != null && doc == null) ...[
              const SizedBox(height: 6),
              Text(_error!, style: TextStyle(color: Colors.red[800], fontSize: 13)),
              TextButton(onPressed: () => _load(regenerate: true), child: const Text('Try again')),
            ] else if (doc != null) ...[
              if (doc['stale'] == true)
                Container(
                  width: double.infinity,
                  margin: const EdgeInsets.only(top: 6),
                  padding: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: Colors.amber.shade100,
                    borderRadius: BorderRadius.circular(6),
                  ),
                  child: const Text('New records were added after this analysis. Tap Update to include them.',
                      style: TextStyle(fontSize: 12)),
                ),
              if (_error != null)
                Padding(
                  padding: const EdgeInsets.only(top: 6),
                  child: Text(_error!, style: TextStyle(color: Colors.red[800], fontSize: 12)),
                ),
              const SizedBox(height: 6),
              if (statusLabel.isNotEmpty)
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: statusColor,
                    borderRadius: BorderRadius.circular(12),
                  ),
                  child: Text(statusLabel,
                      style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.bold)),
                ),
              if (_clean(s['headline']).isNotEmpty)
                Padding(
                  padding: const EdgeInsets.only(top: 8),
                  child: Text(_clean(s['headline']),
                      style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600, height: 1.3)),
                ),
              if (_clean(s['current_state']).isNotEmpty)
                Padding(
                  padding: const EdgeInsets.only(top: 6),
                  child: Text(_clean(s['current_state']), style: const TextStyle(fontSize: 14, height: 1.35)),
                ),
              if (redFlags.isNotEmpty)
                Container(
                  width: double.infinity,
                  margin: const EdgeInsets.only(top: 10),
                  padding: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: Colors.red.shade50,
                    borderRadius: BorderRadius.circular(6),
                    border: Border.all(color: Colors.red.shade200),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Red flags',
                          style: TextStyle(fontWeight: FontWeight.bold, color: Colors.red[800], fontSize: 13)),
                      for (final flag in redFlags)
                        Text('• $flag', style: TextStyle(fontSize: 13, color: Colors.red[900])),
                    ],
                  ),
                ),
              if (actions.isNotEmpty) ...[
                heading('Immediate actions', Icons.priority_high, Colors.red.shade800),
                for (final a in actions)
                  Padding(
                    padding: const EdgeInsets.only(left: 4, bottom: 6),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        if (_clean(a['priority']).isNotEmpty)
                          Container(
                            margin: const EdgeInsets.only(right: 6, top: 1),
                            padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 1),
                            decoration: BoxDecoration(
                              border: Border.all(color: priorityColor(_clean(a['priority']))),
                              borderRadius: BorderRadius.circular(8),
                            ),
                            child: Text(_clean(a['priority']),
                                style: TextStyle(fontSize: 11, color: priorityColor(_clean(a['priority'])))),
                          ),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(_clean(a['action']), style: const TextStyle(fontSize: 13)),
                              if (_clean(a['reason']).isNotEmpty)
                                Text(_clean(a['reason']), style: TextStyle(fontSize: 12, color: Colors.grey[700])),
                            ],
                          ),
                        ),
                      ],
                    ),
                  ),
              ],
              if (problems.isNotEmpty) ...[
                heading('Active problems', Icons.medical_services, Colors.indigo),
                for (final p in problems)
                  bullet(
                    [
                      _clean(p['name']),
                      if (_clean(p['status']).isNotEmpty) '(${_clean(p['status'])})',
                    ].join(' '),
                    detail: _clean(p['since']).isEmpty ? null : 'Since ${_clean(p['since'])}',
                  ),
              ],
              if (medicines.isNotEmpty) ...[
                heading('Current medicines', Icons.medication, Colors.green.shade800),
                for (final m in medicines) bullet(m),
              ],
              if (followUp.isNotEmpty) ...[
                heading('Follow up', Icons.event, Colors.blueGrey.shade700),
                Text(followUp, style: const TextStyle(fontSize: 13)),
              ],
              if (message.isNotEmpty) ...[
                heading('Message for the patient', Icons.chat, Colors.teal.shade800),
                Container(
                  width: double.infinity,
                  padding: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(6),
                    border: Border.all(color: Colors.teal.shade100),
                  ),
                  child: Text(message, style: const TextStyle(fontSize: 13, height: 1.35)),
                ),
                Wrap(
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    TextButton.icon(
                      onPressed: () async {
                        await Clipboard.setData(ClipboardData(text: message));
                        if (context.mounted) {
                          ScaffoldMessenger.of(context).showSnackBar(
                            const SnackBar(content: Text('Message copied')),
                          );
                        }
                      },
                      icon: const Icon(Icons.copy, size: 16),
                      label: const Text('Copy'),
                    ),
                    Text('Sending it by WhatsApp is coming later.',
                        style: TextStyle(fontSize: 11, color: Colors.grey[700])),
                  ],
                ),
              ],
              const SizedBox(height: 8),
              Text(
                [
                  'Based on ${[
                    if (recordCount > 0) '$recordCount record${recordCount == 1 ? '' : 's'}',
                    if (prescriptionCount > 0) '$prescriptionCount prescription${prescriptionCount == 1 ? '' : 's'}',
                  ].join(' and ')}',
                  if (createdAt != null)
                    'analysed ${createdAt.day.toString().padLeft(2, '0')}/${createdAt.month.toString().padLeft(2, '0')}/${createdAt.year}',
                ].join(', '),
                style: TextStyle(fontSize: 11, color: Colors.grey[700]),
              ),
              const SizedBox(height: 4),
              Text(
                'AI analysis for reference only. The treating doctor makes the diagnosis and treatment decisions.',
                style: TextStyle(fontSize: 11, fontStyle: FontStyle.italic, color: Colors.grey[700]),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
