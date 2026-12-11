package com.household.homelibrary

import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import androidx.compose.ui.window.Dialog
import androidx.compose.ui.window.DialogProperties
import kotlinx.coroutines.launch
import org.json.JSONObject

@Composable
fun ReaderFccShareDialog(api: NativeApi, readerId: String, onClose: () -> Unit) {
    val context = LocalContext.current
    val scope = rememberCoroutineScope()
    var data by remember { mutableStateOf<JSONObject?>(null) }
    var code by remember { mutableStateOf<JSONObject?>(null) }
    var error by remember { mutableStateOf("") }
    var busy by remember { mutableStateOf(false) }
    var revoke by remember { mutableStateOf<JSONObject?>(null) }

    fun load() {
        scope.launch {
            busy = true
            try {
                data = api.readerFcc(readerId)
                error = ""
            } catch (e: Exception) {
                error = e.message ?: "Connection failed"
            } finally {
                busy = false
            }
        }
    }

    fun create() {
        scope.launch {
            busy = true
            try {
                code = api.readerFcc(readerId, "code")
                error = ""
            } catch (e: Exception) {
                error = e.message ?: "Could not create the code"
            } finally {
                busy = false
            }
        }
    }

    fun revokeLink(item: JSONObject) {
        scope.launch {
            busy = true
            try {
                api.readerFcc(readerId, "revoke", item.optString("id"))
                code = null
                data = api.readerFcc(readerId)
                error = ""
            } catch (e: Exception) {
                error = e.message ?: "Could not revoke this FCC profile"
            } finally {
                busy = false
            }
        }
    }

    LaunchedEffect(readerId) { load() }
    val links = data?.optJSONArray("links")?.objects()?.filter { !it.optBoolean("revoked") } ?: emptyList()

    Dialog(
        onDismissRequest = onClose,
        properties = DialogProperties(usePlatformDefaultWidth = false, decorFitsSystemWindows = false)
    ) {
        Box(
            Modifier
                .fillMaxSize()
                .background(Color.Black.copy(alpha = 0.70f))
                .padding(16.dp),
            contentAlignment = Alignment.Center
        ) {
            Surface(Modifier.fillMaxWidth().heightIn(max = 680.dp)) {
                Column(
                    Modifier
                        .padding(20.dp)
                        .verticalScroll(rememberScrollState()),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Text("Share with Family Command Center", style = MaterialTheme.typography.titleLarge)
                    Text("Link this household reader to one private FCC profile. FCC can show this reader’s current titles, pages and finished state. Ratings, annual goal, loans, holds, notes, quotes and full reading history stay in Carribrary. No borrower account is needed. The code expires after 10 minutes and works once.")
                    if (busy) LinearProgressIndicator(Modifier.fillMaxWidth())
                    code?.let { c ->
                        PhonePanel {
                            Text("One-time code", style = MaterialTheme.typography.titleMedium)
                            Text(c.optString("code"), style = MaterialTheme.typography.headlineMedium)
                            Text("Server address", style = MaterialTheme.typography.labelMedium)
                            Text(c.optString("serverUrl"), style = MaterialTheme.typography.bodyMedium)
                            Text("Expires " + shortTime(c.optString("expiresAt")) + ". Single use.")
                            Button(onClick = { copyText(context, "FCC one-time code", c.optString("code")) }) {
                                Text("Copy code")
                            }
                        }
                    }
                    if (links.isNotEmpty()) {
                        Text("Connected apps", style = MaterialTheme.typography.titleMedium)
                        links.forEach { link ->
                            Card(Modifier.fillMaxWidth()) {
                                Column(Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                                    Text(link.optString("label"), style = MaterialTheme.typography.titleMedium)
                                    Text("Connected " + link.optString("createdAt").take(10) + (if (link.optString("lastUsedAt").isNotBlank()) " · last used " + link.optString("lastUsedAt").take(10) else ""))
                                    TextButton(enabled = !busy, onClick = { revoke = link }) {
                                        Text("Revoke", color = MaterialTheme.colorScheme.error)
                                    }
                                }
                            }
                        }
                    } else {
                        Text("No Family Command Center profiles are connected to this reader yet.")
                    }
                    if (code == null && data?.optBoolean("configured") == true) {
                        Button(enabled = !busy, onClick = { create() }) { Text("Create a one-time code") }
                    } else if (code == null) {
                        Text("Configure public HTTPS book-list sharing on your server first. FCC needs the public library address.")
                    }
                    if (error.isNotBlank()) Text(error, color = MaterialTheme.colorScheme.error)
                    TextButton(onClick = onClose) { Text("Close") }
                }
            }
        }
    }
    revoke?.let { item ->
        AlertDialog(
            onDismissRequest = { revoke = null },
            title = { Text("Revoke FCC access?") },
            text = { Text("FCC will lose access to this reader. Carribrary reading is not deleted.") },
            confirmButton = {
                TextButton(enabled = !busy, onClick = {
                    val target = item
                    revoke = null
                    revokeLink(target)
                }) { Text("Revoke") }
            },
            dismissButton = { TextButton(onClick = { revoke = null }) { Text("Cancel") } }
        )
    }
}

private fun shortTime(value: String): String = runCatching {
    java.time.format.DateTimeFormatter.ofLocalizedTime(java.time.format.FormatStyle.SHORT)
        .withZone(java.time.ZoneId.systemDefault())
        .format(java.time.OffsetDateTime.parse(value).toInstant())
}.getOrDefault("soon")

private fun copyText(context: Context, label: String, value: String) {
    val clipboard = context.getSystemService(Context.CLIPBOARD_SERVICE) as ClipboardManager
    clipboard.setPrimaryClip(ClipData.newPlainText(label, value))
}
