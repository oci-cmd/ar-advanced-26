// FILE: DepthMask.shader
Shader "Custom/DepthMask"
{
    SubShader
    {
        // Digambar lebih awal sebelum objek geometri 3D lainnya (Queue = Geometry - 1)
        Tags { "Queue"="Geometry-1" }

        // Mematikan penulisan warna RGB ke layar (100% tembus pandang terhadap video kamera)
        ColorMask 0

        // Mengunci jarak fisik objek ke memori Z-Buffer agar menutupi objek di belakangnya
        ZWrite On

        Pass
        {
            // Pass kosong karena tidak ada warna piksel yang perlu dirender
        }
    }
}
