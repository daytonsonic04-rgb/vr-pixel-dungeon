# Rules that travel inside spdvr.aar, and so apply to any app that Unity builds with R8 turned on.

# Saves hold class names, translations are looked up by class name, and rooms, mobs, items, buffs and scenes are made
# by reflection. A renamed or removed class would break existing saves without any error at build time.
-keep class com.shatteredpixel.** { *; }
-keep interface com.shatteredpixel.** { *; }
-keep enum com.shatteredpixel.** { *; }
-keep class com.watabou.** { *; }
-keep interface com.watabou.** { *; }
-keep enum com.watabou.** { *; }

# libGDX: its native code calls back by name, and its JSON skins (text fields) use reflection
-keep class com.badlogic.gdx.** { *; }
-keep interface com.badlogic.gdx.** { *; }
-keep enum com.badlogic.gdx.** { *; }
-keepclasseswithmembernames,includedescriptorclasses class com.badlogic.gdx.** { native <methods>; }

# inner classes are recognised by these (Reflection.isMemberClass), generics are read by libGDX's Json, and the rest
# keeps stack traces readable
-keepattributes InnerClasses,EnclosingMethod,Signature,Exceptions,*Annotation*,SourceFile,LineNumberTable

# parts of libGDX that refer to tools or modules which are not part of the game
-dontwarn com.badlogic.gdx.utils.GdxBuild
-dontwarn com.badlogic.gdx.jnigen.**
-dontwarn com.badlogic.gdx.physics.box2d.utils.Box2DBuild
