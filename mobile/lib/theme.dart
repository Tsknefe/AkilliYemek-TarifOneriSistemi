import 'package:flutter/material.dart';

abstract final class Renk {
  static const bordo = Color(0xFF7A1420);
  static const murekkep = Color(0xFF2A1C1E);
  static const soluk = Color(0xFF66595B);
  static const celik = Color(0xFFCFD6D9);
  static const celikAcik = Color(0xFFE9EDEE);
  static const celikKoyu = Color(0xFFA9B3B7);
  static const zemin = Color(0xFFF6F8F8);
  static const tursu = Color(0xFF456127);
  static const tursuAcik = Color(0xFFE6EDDC);
  static const hardal = Color(0xFFF0C14B);
  static const hardalAcik = Color(0xFFFBF0D0);
  static const uyari = Color(0xFFF8E3E4);
}

ThemeData buildTheme() {
  const condensed = TextStyle(
    fontFamily: 'SofiaSansCondensed',
    fontWeight: FontWeight.w800,
    color: Renk.murekkep,
    height: 1.08,
  );
  final shape = RoundedRectangleBorder(borderRadius: BorderRadius.circular(6));
  final scheme = ColorScheme.fromSeed(seedColor: Renk.bordo).copyWith(
    primary: Renk.bordo,
    onPrimary: Colors.white,
    secondary: Renk.tursu,
    surface: Renk.zemin,
    onSurface: Renk.murekkep,
    outline: Renk.celikKoyu,
  );

  return ThemeData(
    colorScheme: scheme,
    scaffoldBackgroundColor: Renk.zemin,
    fontFamily: 'SofiaSans',
    textTheme: TextTheme(
      headlineLarge: condensed.copyWith(fontSize: 38, color: Renk.bordo),
      headlineMedium: condensed.copyWith(fontSize: 30),
      titleLarge: condensed.copyWith(fontSize: 23),
      titleMedium: condensed.copyWith(fontSize: 19),
      bodyLarge: const TextStyle(fontSize: 17, height: 1.45),
      bodyMedium: const TextStyle(fontSize: 16, height: 1.4),
      bodySmall: const TextStyle(fontSize: 14.5, height: 1.35, color: Renk.soluk),
    ),
    appBarTheme: AppBarTheme(
      backgroundColor: Colors.white,
      foregroundColor: Renk.murekkep,
      surfaceTintColor: Colors.transparent,
      centerTitle: false,
      titleTextStyle: condensed.copyWith(fontSize: 24),
      shape: const Border(bottom: BorderSide(color: Renk.bordo, width: 3)),
    ),
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(
        minimumSize: const Size(64, 48),
        shape: shape,
        textStyle: const TextStyle(fontFamily: 'SofiaSans', fontWeight: FontWeight.w700, fontSize: 16),
      ),
    ),
    outlinedButtonTheme: OutlinedButtonThemeData(
      style: OutlinedButton.styleFrom(
        minimumSize: const Size(64, 48),
        shape: shape,
        side: const BorderSide(color: Renk.bordo, width: 2),
        textStyle: const TextStyle(fontFamily: 'SofiaSans', fontWeight: FontWeight.w700, fontSize: 16),
      ),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: Colors.white,
      border: OutlineInputBorder(borderRadius: BorderRadius.circular(6)),
    ),
    chipTheme: ChipThemeData(
      shape: shape,
      backgroundColor: Colors.white,
      selectedColor: Renk.tursu,
      side: const BorderSide(color: Renk.celikKoyu),
      checkmarkColor: Colors.white,
      labelStyle: const TextStyle(fontFamily: 'SofiaSans', fontSize: 15, color: Renk.murekkep),
      secondaryLabelStyle: const TextStyle(fontFamily: 'SofiaSans', fontSize: 15, color: Colors.white),
    ),
    navigationBarTheme: const NavigationBarThemeData(
      backgroundColor: Colors.white,
      surfaceTintColor: Colors.transparent,
      indicatorColor: Renk.uyari,
    ),
    dividerTheme: const DividerThemeData(color: Renk.celik, space: 1, thickness: 1),
  );
}
