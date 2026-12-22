import 'dart:async';
import 'dart:convert';

import 'package:http/http.dart' as http;

import 'models.dart';

class ApiException implements Exception {
  const ApiException(this.message, [this.status]);
  final String message;
  final int? status;

  @override
  String toString() => message;
}

abstract class TokenStore {
  Future<String?> read(String key);
  Future<void> write(String key, String? value);
}

class Api {
  Api({required this.baseUrl, required this.tokens, http.Client? client}) : _http = client ?? http.Client();

  final String baseUrl;
  final TokenStore tokens;
  final http.Client _http;

  void Function()? onSignedOut;

  String? _access;
  String? _refresh;
  Future<bool>? _refreshing;

  bool get signedIn => _refresh != null;

  Future<void> restore() async => _refresh = await tokens.read('refresh');

  String? image(String? path) {
    if (path == null || path.isEmpty) return null;
    return path.startsWith('http') ? path : '$baseUrl$path';
  }

  Future<void> signIn(String email, String password) async {
    final r = await _raw('POST', '/api/v1/auth/login', {'email': email, 'password': password});
    if (r.statusCode == 401) throw const ApiException('E-posta veya şifre hatalı.');
    await _saveTokens(_decode(r) as Json);
  }

  Future<void> register(String email, String password) async {
    final r = await _raw('POST', '/api/v1/auth/register', {'email': email, 'password': password});
    if (r.statusCode >= 400) throw ApiException(_errorText(r), r.statusCode);
    await signIn(email, password);
  }

  Future<void> signOut() async {
    _access = null;
    _refresh = null;
    await tokens.write('refresh', null);
    onSignedOut?.call();
  }

  Future<List<Ingredient>> ingredients() async =>
      _items(await _call('GET', '/api/v1/ingredients'), Ingredient.fromJson);

  Future<List<RecipeCard>> recipes({String query = '', String? meal}) async {
    final q = Uri(queryParameters: {'q': query, 'meal': ?meal}).query;
    return _items(await _call('GET', '/api/v1/recipes?$q'), RecipeCard.fromJson);
  }

  Future<List<RecipeCard>> favorites() async =>
      _items(await _call('GET', '/api/v1/recipes/favorites'), RecipeCard.fromJson);

  Future<RecipeDetail> recipe(int id) async => RecipeDetail.fromJson(await _call('GET', '/api/v1/recipes/$id') as Json);

  Future<void> setFavorite(int id, bool on) => _call(on ? 'PUT' : 'DELETE', '/api/v1/recipes/$id/favorite');

  Future<void> rate(int id, int score) => _call('PUT', '/api/v1/recipes/$id/rating', {'score': score});

  Future<SubstituteResult> substitutes(int recipeId, int ingredientId) async =>
      SubstituteResult.fromJson(await _call('GET', '/api/v1/recipes/$recipeId/substitutes/$ingredientId') as Json);

  Future<AssistantResult> assistant(String text) async =>
      AssistantResult.fromJson(await _call('POST', '/api/v1/assistant', {'text': text}) as Json);

  Future<RecommendationSet> recommend({
    List<int> ingredientIds = const [],
    List<int> excludeIds = const [],
    int? maxMinutes,
    double? calories,
    String? meal,
    String? diet,
  }) async => RecommendationSet.fromJson(
    await _call('POST', '/api/v1/recommendations', {
      'ingredientIds': ingredientIds,
      'excludeIds': excludeIds,
      'maxMinutes': maxMinutes,
      'caloriesPerServing': calories,
      'meal': meal,
      'diet': diet,
      'top': 20,
    }) as Json,
  );

  Future<List<PlanSummary>> plans() async => _items(await _call('GET', '/api/v1/plans'), PlanSummary.fromJson);

  Future<Plan> plan(int id) async => Plan.fromJson(await _call('GET', '/api/v1/plans/$id') as Json);

  Future<Plan> createPlan({required DateTime start, required int persons, required bool withSnack}) async =>
      Plan.fromJson(
        await _call('POST', '/api/v1/plans', {
          'startDate': start.toIso8601String().substring(0, 10),
          'persons': persons,
          'withSnack': withSnack,
        }) as Json,
      );

  Future<Plan> swapMeal(int itemId) async =>
      Plan.fromJson(await _call('POST', '/api/v1/plans/items/$itemId/swap') as Json);

  Future<void> deletePlan(int id) => _call('DELETE', '/api/v1/plans/$id');

  Future<List<ShoppingItem>> shopping(int planId) async =>
      _items(await _call('GET', '/api/v1/plans/$planId/shopping'), ShoppingItem.fromJson);

  Future<List<String>> markets() async => (await _call('GET', '/api/v1/prices/markets') as List).cast<String>();

  Future<void> addPrice({
    required int ingredientId,
    required String market,
    required double price,
    required double amount,
    required String unit,
  }) => _call('POST', '/api/v1/prices', {
    'ingredientId': ingredientId,
    'market': market,
    'price': price,
    'amount': amount,
    'unit': unit,
  });

  Future<ProfileInfo> profile() async => ProfileInfo.fromJson(await _call('GET', '/api/v1/profile') as Json);

  Future<ProfileInfo> saveProfile(Profile p) async =>
      ProfileInfo.fromJson(await _call('PUT', '/api/v1/profile', p.toJson()) as Json);

  Future<({List<Option> diets, List<Option> allergens})> profileOptions() async {
    final j = await _call('GET', '/api/v1/profile/options') as Json;
    return (diets: _items(j['diets'], Option.fromJson), allergens: _items(j['allergens'], Option.fromJson));
  }

  Future<void> setFood(String kind, int ingredientId, bool on) =>
      _call(on ? 'PUT' : 'DELETE', '/api/v1/profile/$kind/$ingredientId');

  List<T> _items<T>(dynamic json, T Function(Json) map) => (json as List).map((e) => map(e as Json)).toList();

  Future<dynamic> _call(String method, String path, [Json? body]) async {
    if (_access == null && !await _refreshTokens()) return _expired();

    var r = await _raw(method, path, body);
    if (r.statusCode == 401) {
      _access = null;
      if (!await _refreshTokens()) return _expired();
      r = await _raw(method, path, body);
    }
    return _decode(r);
  }

  Future<Never> _expired() async {
    await signOut();
    throw const ApiException('Oturumun sona erdi. Tekrar giriş yap.', 401);
  }

  Future<bool> _refreshTokens() => _refreshing ??= _doRefresh().whenComplete(() => _refreshing = null);

  Future<bool> _doRefresh() async {
    final token = _refresh;
    if (token == null) return false;
    final r = await _raw('POST', '/api/v1/auth/refresh', {'refreshToken': token});
    if (r.statusCode == 401) return false;
    await _saveTokens(_decode(r) as Json);
    return true;
  }

  Future<void> _saveTokens(Json j) async {
    _access = j['accessToken'] as String;
    _refresh = j['refreshToken'] as String;
    await tokens.write('refresh', _refresh);
  }

  Future<http.Response> _raw(String method, String path, [Json? body]) async {
    final request = http.Request(method, Uri.parse('$baseUrl$path'));
    if (_access != null) request.headers['Authorization'] = 'Bearer $_access';
    if (body != null) {
      request.headers['Content-Type'] = 'application/json';
      request.body = jsonEncode(body);
    }
    try {
      return await http.Response.fromStream(await _http.send(request).timeout(const Duration(seconds: 30)));
    } on TimeoutException {
      throw const ApiException('Sunucu yanıt vermedi. Tekrar dene.');
    } on ApiException {
      rethrow;
    } catch (_) {
      throw const ApiException('Sunucuya bağlanılamadı. İnternetini kontrol edip tekrar dene.');
    }
  }

  dynamic _decode(http.Response r) {
    if (r.statusCode >= 400) throw ApiException(_errorText(r), r.statusCode);
    return r.bodyBytes.isEmpty ? null : jsonDecode(utf8.decode(r.bodyBytes));
  }

  String _errorText(http.Response r) {
    if (r.statusCode == 429) return 'Çok sık istek yapıldı. Bir dakika sonra tekrar dene.';
    try {
      final j = jsonDecode(utf8.decode(r.bodyBytes));
      if (j is Map) {
        if (j['errors'] case final Map errors when errors.isNotEmpty) {
          return errors.values.expand((e) => e as List).toSet().join('\n');
        }
        if (j['detail'] case final String detail) return detail;
      }
    } catch (_) {}
    return r.statusCode == 404 ? 'Kayıt bulunamadı.' : 'İşlem tamamlanamadı. Tekrar dene.';
  }
}
