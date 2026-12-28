import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { join, relative, resolve } from "node:path";
import { pathToFileURL } from "node:url";

const root = resolve(import.meta.dirname, "../..");
const compiler = process.env.TSONIC_ROOT ?? join(root, "../tsonic");
const moduleFile = join(compiler, "test/architecture/native-files.mjs");
const { checkNativeFiles } = await import(pathToFileURL(moduleFile).href);

const approved = [];
// Frozen unapproved source. Retire a row with its file. Never add rows here.
const remaining = [
    ["src/console.cs", 85, "7553ac05f7ff023be90f4c751c7fe8b0797f41c32dc65f6ed18f43f11d7391ee"],
    ["src/crypto/bytes.cs", 47, "58ec0a8d4ff6257b4bbf76d414e51f1c9ce543c4cb89043251770abcf4f3f6af"],
    ["src/crypto/cipher.cs", 128, "1cb02732dbcd145a65ee24300e3a29df579d5771ec62322016ea0d727dd83532"],
    ["src/crypto/derive.cs", 97, "ab623a2d30b63cfb9ea235c30d673c213bf821ee4d369c42a5bf5e9e54a08491"],
    ["src/crypto/evp.cs", 549, "2942c49d6df22655289af3be656a16ac754b6a44e6fef6a8e8bbe5433e893af8"],
    ["src/crypto/evp_ctr.cs", 35, "74e6b66ad2f9ba36c1e41cdd6c779e5cae21d02984a339ced3acc06e79e87fbe"],
    ["src/crypto/evp_native.cs", 68, "474dec4055d714f9760c007ea8b2e2ccf287dffe6ced6af42088c0e862d3b1a4"],
    ["src/crypto/evp_wrap.cs", 52, "f63c5d007d324422784421fbe0c47e60f7ce610dec7be470908269a8356e5651"],
    ["src/crypto/fields.cs", 242, "26791a7e5fbd05f1ad93fef3b25ca26e45c58b341ecbcb8534fa3abfb839f507"],
    ["src/crypto/handles.cs", 74, "ce74299f1f753606f590e59a193c9efb76842e887606773d3f1d7811f9ca39f2"],
    ["src/crypto/keys.cs", 257, "ddbb4f417fd10f312ef9beebbf95f92492762dd964603b7caaab55901b2ff931"],
    ["src/crypto/signature.cs", 109, "68c87602c69ab8a98bd48235e26cfa7613017f6c5417f83ac29d6b7bd1ba5c88"],
    ["src/date.cs", 76, "48fa9fcb590064171243b857f80da3de549fefaba1d57e6e46ba005426862b67"],
    ["src/events/wake.cs", 30, "343bf2ff658936f2c8290d60025ad8702e61c868fb7dab64a0ef65eb11bbebf5"],
    ["src/fetch/blob.cs", 23, "41187be7e8b5624d42ccbcfe2c39f897b95057d54340033c48dc7e7eb7fd9302"],
    ["src/fetch/pool.cs", 8, "d40eb0aedc987bc307f5cfad1c63a4eeedaf81c5ea21267d479213ae3eba72d0"],
    ["src/intl/closer.cs", 15, "aa6dea7a500cfb3b996e069aa68d465811917f0127a00f76994db2504439d987"],
    ["src/intl/collator.cs", 155, "22bc39d5b1afa84ce5ef91a8562e002d7b54b00590e169aaeae2c2aa00ab64c2"],
    ["src/intl/dates.cs", 227, "47685e79040e10b1d81e9a1c78daa80d299230446f9341fb1204948d5ca00696"],
    ["src/intl/display.cs", 182, "98c968ccfbefe132469623e638cca881891d05aeb5eccbb5261cdf8014f8864a"],
    ["src/intl/formatted.cs", 78, "343ea8efcda39e39c7f7e4aa8bf15580cde80d6b7cfd32368012fb58b6d7c7ba"],
    ["src/intl/icu.cs", 72, "bf187bc3c27190eb0727afc6ac64201413329e2ba72090e6098b8a7792976609"],
    ["src/intl/lists.cs", 92, "7371ac677ca1bf1140420327ee5084a774703734e30d522114da11934d86aece"],
    ["src/intl/locale.cs", 158, "685e7cbb7ed181571133a5858c7369d704f328d391cc5070eab651a80e212652"],
    ["src/intl/numbers.cs", 250, "8578fcd3a2242ff6b4cc7888115df0cb5e7f4c154dff115bd36181ce16081133"],
    ["src/intl/parts.cs", 38, "d5d3265e9d4a65e1d21186979a8f8d4a5328e623e48024791e17d4145641d5c7"],
    ["src/intl/patterns.cs", 161, "e99ef0b9658feb296e87c7ca5f6e7028c7821c198f54b39edc3d1608496daef9"],
    ["src/intl/plurals.cs", 179, "49b141ae1e08f401aee60dcf73ba9ecf478a26212d0e6ae06364e7b0854333d0"],
    ["src/intl/relative.cs", 91, "e883ee9bfffa7b8fcb537f5770d5822cc2b9cd7b4522c3495790363fed933fc0"],
    ["src/intl/segmenter.cs", 80, "65aad16ee0d9cbaa5232ba5451e47acf58b0cda060c5d6e98f42eaf6b0b9482d"],
    ["src/intl/tags.cs", 93, "ad749513a6fced1fff811fd08f7cfb49635420236b192e5ce017de2472e6b44a"],
    ["src/intl/values.cs", 179, "18318b2fc6aa963ea52e31e6a12df500fb36082f3d7b6d7be92a619b802ad1cf"],
    ["src/math.cs", 75, "d977c0d8f6042497a5200a84882160163e0bf61963e333dd64e5ab67838ec5c6"],
    ["src/network/address.cs", 163, "3799d83e6b5cbe3bb5914ccdbc6a5c007c37b862ffc8164d5b17acf71acf6a20"],
    ["src/network/context.cs", 174, "6fc27d39427977134927dc95fc9ecdb9c81da383b128a9cf069ac22e1ca3a8ef"],
    ["src/network/framing.cs", 13, "e8acdac8524a3c2eaabbd484f5eadc85f77d37e3c52ce3254721f88b1b48b9cb"],
    ["src/network/options.cs", 133, "722096129a0bee03fa2adf3b674ed482dfcf320c4a0f85c4b0d4ce5ba44b03bf"],
    ["src/network/path.cs", 75, "2159715237a539f374adb338faeabe17b9878709ba923ec25faf63ed9151e7b7"],
    ["src/network/pool.cs", 148, "566b2f47d2cbf777fb429ec3a133913c945a38719ea8e803d37c8e122b052355"],
    ["src/network/socket.cs", 325, "053cd336aba16862a4f677445ece9b3d32b102ee1a12fdcb3fe2750b096d2c2c"],
    ["src/network/tls.cs", 225, "b4fe7b891672e324df8f2a1de7f5772e7f34796fe84ad0ba42914f84209d5219"],
    ["src/number.cs", 45, "8b062d40dc1d98dfd2a422374541141d97d36f8aa435bc5858d4add39e422fd2"],
    ["src/performance/clock.cs", 130, "48127597ba41ced77ca85b397927d22e2c5a1f364638206aba1b40617f8f3d36"],
    ["src/streams/brotli.cs", 50, "dc7a2f6cf19006239d2a2d53f2920edbae0ec2c328ceef4b23b260b32134ec4b"],
    ["src/streams/compression.cs", 243, "5afb7e723cbb8ecb4d07d7e3b68f44dade5e8bc2dbdfc9556157654d09ef4d93"],
    ["src/streams/input.cs", 24, "beb118f8fee25b763ddf16cabfbe4c7695350f0f8f4e310a0ae23892dcfce15e"],
    ["src/subscriptions/report.cs", 10, "452f9295ab662d5629f419d4516be71cc7612eab4bd90bd74494633fc5a8ec87"],
    ["src/system/Bundled.cs", 33, "ff255a34d9d486be0e33018b8e56898e3953f8a3cbeeb2582aa48d3766ed85f6"],
    ["src/system/Dispatch.cs", 14, "8a1f5e4e415b7d98e96feecad219cd2b384f7ff627d7b1c4311fb10d932ce291"],
    ["src/system/HostError.cs", 105, "cfe4b8e68024034c69c13f8f8b699dd3ecdafb11651645a8dbc35e9c7696709b"],
    ["src/system/Kept.cs", 36, "7ed488192e56bfe740166e9cfb1d3c973d134e04eea63f40b96a0a20ac944705"],
    ["src/text/base64.cs", 62, "b801fbc1b1ced80025ad392079e370a9883c712f3a3240615ff4ef52d8144d18"],
    ["src/text/join.cs", 24, "4ab5b74e7f4a667979eff2e5b2ef7ace9eb9ea90ab80c3e9fdfe59c6955f70a8"],
    ["src/timers.cs", 25, "f9ab9a85d551f30bd9cd0ca1a1c1b494b0367200d86c3a15c23f916ad1885f4b"],
    ["src/timers/handles.cs", 116, "87c3905a57a7582ff0eff29e5df06735a5eb02f7217bf0fe30a0a7ff95b3179c"],
    ["src/url/host.cs", 50, "eb49f502f82152962e35f9a97f8b1313d7f02be4fbb4846a66bf43e90f6955f5"],
    ["src/websocket/frames.cs", 31, "84715bb787327cc33b54f9b8af4afccaefd0caa79f77596447d00ff32841a127"],
    ["src/websocket/lifetime.cs", 7, "1d1f4ca3326d06e5e27f829463b065ff390ec28cc46ffe1ca8761953d09142bb"],
    ["test/architecture/limits/Program.cs", 58, "10ce3d4b9f55254f2811f013b173269fd824149e60fc13a7971a55690bc75b46"],
    ["test/cost/web.cs", 84, "c0b1f0d7db2a99328c2b2d42acc8dc59c01d9fedcdb2d8b2db40b7354e4e0408"],
    ["test/native/Blob.cs", 15, "00b385d6928f054ad26cd61750b2fdd8d54c191912c0b45ae7acf3a150a60462"],
    ["test/native/Clock.cs", 61, "cc637eb3a177190dc8f4e7cf84d9ced4e36ad27934095e7784e1405757e9fa93"],
    ["test/native/Compression.cs", 112, "8327d3d5b219a42c42254f54cef61fd409d87582d4e47c159943e4f6fbe75cf9"],
    ["test/native/Datagram.cs", 70, "8ca33b4f54e8d6fc0791553cac3c18badd62cb28ba3523dc053ed3286ced98ad"],
    ["test/native/Frame.cs", 17, "afddef068918f8fc4eeb901a7320bce566e3751bda89016a70aed33827b72c1a"],
    ["test/native/Network.cs", 139, "6431ded90a3789ae758a5fbc9d8524a25bbb8d8e18cde986fa1510bf49a1cb0a"],
    ["test/native/Numbers.cs", 35, "d6a91b853248459f60570a964e4e200422ee8e52d6d3b5c9cf10cd7796d96843"],
    ["test/native/Output.cs", 44, "19537a1a0dd49d78969794f76549a1af7cb1c22240fa3963e7ba21b0f0b87351"],
    ["test/native/Pool.cs", 53, "63e04d67efa71cafb61d9cd1bb18a3e1bb7332a6a5e356edeef28fe3cc44dd1e"],
    ["test/native/Pressure.cs", 61, "bbf4ee85fc59228fc42caf72b9058f24b1aef21f66a6679049384f6bd5bfb2d6"],
    ["test/native/Signal.cs", 20, "dc3bb6abdec5f27ee6b2148e841657dc01db2f91838ee641bf2dc770b5576871"],
    ["test/native/Timers.cs", 81, "db306dc879adfdf3510fd7f4e2a16caf78130e14d44f7d99416f693a535a77ba"],
    ["test/native/Tls.cs", 148, "765003ae999d9c2692d51c14ebc7992485e5332fe74b59d030acf8d32a45a510"],
    ["test/native/UrlHost.cs", 13, "3d93acaf87f9c43f2a4acb6dd6825747bc6685b6bfb3cbfb8d0614b40ead0b75"],
    ["test/native/WebCrypto.cs", 128, "59c7663d63c17d1627a5ff9e15ae4f6ee27378bfde018ddf0f31210e6b8814d9"],
    ["test/native/intl/collator.cs", 22, "4e7ac489c1668bc07d3753371a77e59b94efdb27e4354ef5e1eb3fd0e1cf5803"],
    ["test/native/intl/date.cs", 17, "af35b9ef62b5cddc581d826562a8001347f67d9ecb8ef76ecac00ebaf099804c"],
    ["test/native/intl/dates.cs", 25, "7e4d6f0117404de9bd3b49481b0114a6c1fc0585e0e766f8a623f529c4c92f30"],
    ["test/native/intl/display.cs", 22, "305a07a4fc8d80744880c3da03089424f9be7786047ce5e9899f57b75a3e1f22"],
    ["test/native/intl/intl-all.cs", 23, "522c4e5222353a431e4bafac89fec76d30f463f7d5b55645885240c6c6aedec2"],
    ["test/native/intl/lists.cs", 14, "540345d48545e14eb4e74029b265d16c514075a97932cdcad4d6eedc8f1a0007"],
    ["test/native/intl/locale.cs", 17, "36a742ea4043d1d57b7560d971534de0c938dab9b479a7bf13c3ce3944765bc9"],
    ["test/native/intl/numbers.cs", 20, "7fe29d723f84307601e9cba6555710824c4ded02bbf9c8123747b4b71189b4a0"],
    ["test/native/intl/parts.cs", 24, "46038250b601cd4ba2b063c7517dc1e24fe83d9b7ae269ba32d9929a18bc49ce"],
    ["test/native/intl/plurals.cs", 15, "72a54d8112df7352b78380ad5e0885f881487e89422da941d6407049dd481e2a"],
    ["test/native/intl/relative.cs", 13, "ede957ba2c000c1c8be7cbb8d526c8391a17626edd928e1c0c39737ddb61b0c6"],
    ["test/native/intl/segmenter.cs", 17, "dee2b27b0b2e91efe63073e4e99434291e7cc5cb03a0c7a1757409b500c87f69"],
    ["test/native/intl/tags.cs", 15, "8afc3abb9b144256d7cf9881d319beff6050e738c13ee9552bcd545a2e05fa5b"],
    ["test/native/intl/values.cs", 23, "c50f8d32e62b72548b74c8df8d7947bcd2d45b858cbcfbdba452ec41f0b6cc3a"],
];

checkNativeFiles(root, approved, remaining);
if (process.argv.includes("--publish")) {
    const folder = process.cwd();
    const prefix = relative(root, folder);
    assert(!prefix.startsWith(".."), "Run from the package being published");
    const { files } = JSON.parse(readFileSync(join(folder, "package.json"), "utf8"));
    assert(Array.isArray(files) && files.length > 0, "Explicit package contents required");
    const published = files.map(file => {
        assert(/^[a-zA-Z0-9_-][a-zA-Z0-9_.-]*(?:\/[a-zA-Z0-9_.-]+)*$/.test(file)
            && !file.split("/").some(part => part === "." || part === ".."), "Expected an exact package path");
        return join(prefix, file);
    });
    for (const [path] of remaining) {
        assert(!published.some(file => path === file || path.startsWith(file + "/")),
            "Unapproved native file in package " + path);
    }
}
