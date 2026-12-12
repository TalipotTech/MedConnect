// Saves a generated file for the user. On the web the browser downloads it; on
// Android/iOS it is written to the temp folder and handed to the share sheet, so the
// user can save it to Files/Drive or send it on WhatsApp/email.
// Same split as pwa_update_service.dart: dart:html is not available on mobile builds.
export 'file_saver_io.dart' if (dart.library.html) 'file_saver_web.dart';
