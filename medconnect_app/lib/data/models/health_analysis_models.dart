// Health Analysis Models
class HealthInsights {
  final String summary;
  final List<String>? likelyConditions;
  final List<HealthAlert> alerts;
  final HealthRecommendations recommendations;
  final String? expectedTimeline;

  HealthInsights({
    required this.summary,
    this.likelyConditions,
    required this.alerts,
    required this.recommendations,
    this.expectedTimeline,
  });

  factory HealthInsights.fromJson(Map<String, dynamic> json) {
    return HealthInsights(
      summary: json['summary'] ?? '',
      likelyConditions: (json['likelyConditions'] as List?)?.cast<String>(),
      alerts: (json['alerts'] as List?)
              ?.map((e) => HealthAlert.fromJson(e))
              .toList() ??
          [],
      recommendations: json['recommendations'] != null
          ? HealthRecommendations.fromJson(json['recommendations'])
          : HealthRecommendations(),
      expectedTimeline: json['expectedTimeline'],
    );
  }
}

class HealthAlert {
  final String severity; // high, medium, low
  final String title;
  final String description;
  final String? actionRequired;

  HealthAlert({
    required this.severity,
    required this.title,
    required this.description,
    this.actionRequired,
  });

  factory HealthAlert.fromJson(Map<String, dynamic> json) {
    return HealthAlert(
      severity: json['severity'] ?? 'low',
      title: json['title'] ?? '',
      description: json['description'] ?? '',
      actionRequired: json['actionRequired'],
    );
  }
}

class HealthRecommendations {
  final List<String>? lifestyle;
  final List<String>? dietary;
  final List<String>? activity;
  final List<String>? sleep;
  final List<String>? monitoring;
  final List<String>? seekHelpIf;

  HealthRecommendations({
    this.lifestyle,
    this.dietary,
    this.activity,
    this.sleep,
    this.monitoring,
    this.seekHelpIf,
  });

  factory HealthRecommendations.fromJson(Map<String, dynamic> json) {
    return HealthRecommendations(
      lifestyle: (json['lifestyle'] as List?)?.cast<String>(),
      dietary: (json['dietary'] as List?)?.cast<String>(),
      activity: (json['activity'] as List?)?.cast<String>(),
      sleep: (json['sleep'] as List?)?.cast<String>(),
      monitoring: (json['monitoring'] as List?)?.cast<String>(),
      seekHelpIf: (json['seekHelpIf'] as List?)?.cast<String>(),
    );
  }
}
