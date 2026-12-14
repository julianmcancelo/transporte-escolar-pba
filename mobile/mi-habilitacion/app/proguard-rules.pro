# Reglas R8/ProGuard para Mi Habilitación
-keepattributes Signature,*Annotation*,EnclosingMethod,InnerClasses
-keep class ar.gob.pba.mihabilitacion.data.** { *; }
-dontwarn com.google.errorprone.annotations.**
-dontwarn javax.annotation.**
