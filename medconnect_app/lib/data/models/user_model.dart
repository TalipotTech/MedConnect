import 'package:json_annotation/json_annotation.dart';

part 'user_model.g.dart';

@JsonSerializable()
class UserModel {
  final int id;
  final String phone;
  final String? email;
  final String role;
  final bool isVerified;
  final int? profileId;

  UserModel({
    required this.id,
    required this.phone,
    this.email,
    required this.role,
    required this.isVerified,
    this.profileId,
  });

  factory UserModel.fromJson(Map<String, dynamic> json) =>
      _$UserModelFromJson(json);

  Map<String, dynamic> toJson() => _$UserModelToJson(this);
}

@JsonSerializable()
class TokenModel {
  final String accessToken;
  final String refreshToken;
  final UserModel? user;

  TokenModel({
    required this.accessToken,
    required this.refreshToken,
    this.user,
  });

  factory TokenModel.fromJson(Map<String, dynamic> json) =>
      _$TokenModelFromJson(json);

  Map<String, dynamic> toJson() => _$TokenModelToJson(this);
}
