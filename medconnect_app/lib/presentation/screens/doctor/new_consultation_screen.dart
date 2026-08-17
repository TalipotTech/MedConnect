import 'package:flutter/material.dart';

class NewConsultationScreen extends StatelessWidget {
  final int patientId;
  
  const NewConsultationScreen({super.key, required this.patientId});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('New Consultation'),
      ),
      body: Center(
        child: Text('New Consultation for Patient ID: $patientId - Coming Soon'),
      ),
    );
  }
}
