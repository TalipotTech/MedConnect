import 'package:flutter/material.dart';

class PrescriptionScreen extends StatelessWidget {
  final int patientId;
  
  const PrescriptionScreen({super.key, required this.patientId});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('New Prescription'),
      ),
      body: Center(
        child: Text('New Prescription for Patient ID: $patientId - Coming Soon'),
      ),
    );
  }
}
