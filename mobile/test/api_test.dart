import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';
import 'package:porsiyon/api.dart';
import 'package:porsiyon/models.dart';

class MemoryStore implements TokenStore {
  final values = <String, String>{};
  @override
  Future<String?> read(String key) async => values[key];
  @override
  Future<void> write(String key, String? value) async => value == null ? values.remove(key) : values[key] = value;
}

http.Response json(Object body, [int status = 200]) =>
    http.Response.bytes(utf8.encode(jsonEncode(body)), status, headers: {'content-type': 'application/json'});

void main() {
  test('süresi dolan oturum bir kez yenilenir', () async {
    var refreshes = 0;
    final api = Api(
      baseUrl: 'http://test',
      tokens: MemoryStore()..values['refresh'] = 'r1',
      client: MockClient((r) async {
        if (r.url.path.endsWith('/refresh')) {
          refreshes++;
          return json({'accessToken': 'a$refreshes', 'refreshToken': 'r2'});
        }
        return r.headers['Authorization'] == 'Bearer a1'
            ? json([
                {'id': 1, 'name': 'Domates', 'aisle': 'Sebze'},
              ])
            : json({}, 401);
      }),
    );
    await api.restore();
    final results = await Future.wait([api.ingredients(), api.ingredients()]);
    expect(results.first.single.name, 'Domates');
    expect(refreshes, 1);
  });

  test('yenileme reddedilirse çıkış yapılır', () async {
    var signedOut = false;
    final store = MemoryStore()..values['refresh'] = 'eski';
    final api = Api(baseUrl: 'http://test', tokens: store, client: MockClient((_) async => json({}, 401)))
      ..onSignedOut = () => signedOut = true;
    await api.restore();
    await expectLater(api.plans(), throwsA(isA<ApiException>()));
    expect(signedOut, isTrue);
    expect(store.values, isEmpty);
  });

  test('sayılar Türkçe yazılır ve okunur', () {
    expect(formatNumber(1.5), '1,5');
    expect(formatNumber(200), '200');
    expect(parseNumber('74,5'), 74.5);
    expect(foldTr('IŞIK İğde'), 'isik igde');
  });
}
