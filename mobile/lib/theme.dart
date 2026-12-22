import 'package:flutter/material.dart';

abstract final class Renk {
  static const bordo = Color(0xFFA3182A);
  static const murekkep = Color(0xFF2A1517);
  static const soluk = Color(0xFF6D5557);
  static const celik = Color(0xFFEADFDD);
  static const celikAcik = Color(0xFFF9F3F1);
  static const celikKoyu = Color(0xFFD9C8C5);
  static const zemin = Color(0xFFFFFFFF);
  static const tursu = Color(0xFF1F7A6F);
  static const tursuAcik = Color(0xFFDFF0E4);
  static const hardal = Color(0xFFF4B63F);
  static const hardalAcik = Color(0xFFFDEEC6);
  static const uyari = Color(0xFFFDE3DE);
}

ThemeData buildTheme() {
  const condensed = TextStyle(
    fontFamily: 'Bricolage',
    fontWeight: FontWeight.w800,
    color: Renk.murekkep,
    height: 1.08,
    letterSpacing: -0.5,
  );
  const shape = StadiumBorder();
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
      headlineLarge: condensed.copyWith(fontSize: 36, color: Renk.bordo),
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
      shape: const Border(bottom: BorderSide(color: Renk.celik)),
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
        foregroundColor: Renk.murekkep,
        side: const BorderSide(color: Renk.murekkep, width: 2),
        textStyle: const TextStyle(fontFamily: 'SofiaSans', fontWeight: FontWeight.w700, fontSize: 16),
      ),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: Colors.white,
      border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
    ),
    chipTheme: ChipThemeData(
      shape: shape,
      backgroundColor: Colors.white,
      selectedColor: Renk.murekkep,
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
