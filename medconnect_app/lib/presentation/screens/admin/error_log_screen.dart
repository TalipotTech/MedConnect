import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import '../../../core/network/api_client.dart';
import '../../../core/network/api_error.dart';
import '../../widgets/app_layout.dart';
import '../../widgets/breadcrumbs.dart';

/// Admin Error Log: failures users ran into, newest first. Each row carries the ERR- reference
/// the user was shown, so a support report can be matched to the technical details here.
class ErrorLogScreen extends StatefulWidget {
  const ErrorLogScreen({super.key});

  @override
  State<ErrorLogScreen> createState() => _ErrorLogScreenState();
}

class _ErrorLogScreenState extends State<ErrorLogScreen> {
  late Future<List<Map<String, dynamic>>> _entries;
  final _search = TextEditingController();
  String _query = '';

  @override
  void initState() {
    super.initState();
    _entries = _load();
  }

  @override
  void dispose() {
    _search.dispose();
    super.dispose();
  }

  Future<List<Map<String, dynamic>>> _load() async {
    final response = await ApiClient().get('/admin/error-logs', queryParameters: {'take': 200});
    final data = response.data is Map ? response.data['data'] : null;
    return data is List ? data.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList() : [];
  }

  void _refresh() => setState(() => _entries = _load());

  bool _matches(Map<String, dynamic> e) {
    if (_query.isEmpty) return true;
    final haystack = [e['reference'], e['area'], e['entityId'], e['message'], e['userPhone'], e['role']]
        .whereType<String>()
        .join(' ')
        .toLowerCase();
    return haystack.contains(_query.toLowerCase());
  }

  @override
  Widget build(BuildContext context) {
    return AppLayout(
      breadcrumbs: const [
        BreadcrumbItem(label: 'Dashboard', icon: Icons.dashboard, route: '/dashboard'),
        BreadcrumbItem(label: 'Error Log', icon: Icons.bug_report),
      ],
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 16, 16, 8),
            child: Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _search,
                    decoration: const InputDecoration(
                      prefixIcon: Icon(Icons.search),
                      hintText: 'Reference (ERR-…), area, phone, message',
                      border: OutlineInputBorder(),
                      isDense: true,
                    ),
                    onChanged: (v) => setState(() => _query = v.trim()),
                  ),
                ),
                IconButton(icon: const Icon(Icons.refresh), tooltip: 'Refresh', onPressed: _refresh),
              ],
            ),
          ),
          Expanded(
            child: FutureBuilder<List<Map<String, dynamic>>>(
              future: _entries,
              builder: (context, snapshot) {
                if (snapshot.connectionState != ConnectionState.done) {
                  return const Center(child: CircularProgressIndicator());
                }
                if (snapshot.hasError) {
                  return Center(
                    child: Padding(
                      padding: const EdgeInsets.all(24),
                      child: Text(
                        friendlyApiError(snapshot.error!, fallback: "Couldn't load the error log."),
                        textAlign: TextAlign.center,
                      ),
                    ),
                  );
                }
                final entries = (snapshot.data ?? []).where(_matches).toList();
                if (entries.isEmpty) {
                  return Center(
                    child: Text(_query.isEmpty ? 'No errors recorded.' : 'No errors match "$_query".'),
                  );
                }
                return RefreshIndicator(
                  onRefresh: () async => _refresh(),
                  child: ListView.builder(
                    padding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
                    itemCount: entries.length,
                    itemBuilder: (context, i) => _ErrorCard(entry: entries[i]),
                  ),
                );
              },
            ),
          ),
        ],
      ),
    );
  }
}

class _ErrorCard extends StatelessWidget {
  final Map<String, dynamic> entry;

  const _ErrorCard({required this.entry});

  @override
  Widget build(BuildContext context) {
    final created = DateTime.tryParse(entry['createdAt']?.toString() ?? '')?.toLocal();
    final causes = (entry['causes'] as List?)?.whereType<String>().toList() ?? const [];
    final who = [entry['role'], entry['userPhone']].whereType<String>().where((s) => s.isNotEmpty).join(' · ');
    final muted = Theme.of(context).textTheme.bodySmall?.copyWith(color: Colors.grey[700]);

    return Card(
      margin: const EdgeInsets.only(top: 8),
      child: ExpansionTile(
        leading: const Icon(Icons.error_outline, color: Colors.red),
        title: Text(
          '${entry['reference'] ?? ''}  ·  ${entry['area'] ?? 'Error'}',
          style: const TextStyle(fontWeight: FontWeight.w600),
        ),
        subtitle: Text(
          [
            if (created != null) DateFormat('d MMM yyyy, HH:mm').format(created),
            if (who.isNotEmpty) who,
          ].join('  ·  '),
        ),
        childrenPadding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
        expandedCrossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SelectableText(entry['message']?.toString() ?? '', style: const TextStyle(fontWeight: FontWeight.w500)),
          if (entry['errorType'] != null) ...[
            const SizedBox(height: 4),
            Text('Type: ${entry['errorType']}', style: muted),
          ],
          for (final cause in causes) ...[
            const SizedBox(height: 4),
            SelectableText('Caused by: $cause', style: muted),
          ],
          const SizedBox(height: 8),
          if (entry['entityId'] != null) SelectableText('Record: ${entry['entityId']}', style: muted),
          if (entry['path'] != null) SelectableText('Request: ${entry['path']}', style: muted),
        ],
      ),
    );
  }
}
